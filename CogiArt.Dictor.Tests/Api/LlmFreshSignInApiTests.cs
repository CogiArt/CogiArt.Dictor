// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using CogiArt.Common.Api.Auth.Sessions;
using CogiArt.Dictor.Tests.Integration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// Adding an AI provider and pointing one at another address need a fresh sign-in (CogiArt.Common R1), since both decide where
/// prompts and keys go.
/// </summary>
[TestFixture]
public class LlmFreshSignInApiTests
{
    private const string ProvidersPath = "/api/llm/providers";
    private const string StepUpPath = "/api/session/step-up";
    private const string FreshSignInHeader = "X-Kc-Fresh-Sign-In";

    private DictorApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [Test]
    public Task Adding_a_provider_needs_a_fresh_sign_in() =>
        NeedsAFreshSignInAsync(client => client.PostAsJsonAsync(
            ProvidersPath,
            new { providerId = "own-test", providerName = "Own test", priority = 1, requiresApiKey = false, baseUrl = "http://127.0.0.1:9/v1/" }));

    [Test]
    public Task Pointing_a_provider_at_another_address_needs_a_fresh_sign_in() =>
        NeedsAFreshSignInAsync(client => client.PutAsJsonAsync(
            $"{ProvidersPath}/ollama", new { baseUrl = "http://192.168.1.20:11434/v1/" }));

    private async Task NeedsAFreshSignInAsync(Func<HttpClient, Task<HttpResponseMessage>> write)
    {
        var clock = new SettableClock(DateTimeOffset.UtcNow);
        _factory = new DictorApiFactory(services: services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(clock);
        });
        using var client = await _factory.CreateSignedInClientAsync();
        clock.Advance(TimeSpan.FromMinutes(OwnerSessionDefaults.FreshMinutes + 1));

        var stale = await write(client);
        (await client.PostAsJsonAsync(StepUpPath, new { password = DictorApiFactory.TestOwnerPassword })).EnsureSuccessStatusCode();
        var fresh = await write(client);

        stale.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        stale.Headers.GetValues(FreshSignInHeader).ShouldBe(["required"]);
        fresh.IsSuccessStatusCode.ShouldBeTrue($"{fresh.StatusCode}: {await fresh.Content.ReadAsStringAsync()}");
        fresh.Headers.Contains(FreshSignInHeader).ShouldBeFalse();
    }

    private sealed class SettableClock(DateTimeOffset start) : TimeProvider
    {
        private DateTimeOffset _now = start;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;
    }
}

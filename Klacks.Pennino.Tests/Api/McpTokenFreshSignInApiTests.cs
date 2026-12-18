// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using Klacks.Common.Api.Auth;
using Klacks.Common.Api.Auth.Sessions;
using Klacks.Pennino.Tests.Integration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// Creating an MCP token needs a fresh sign-in (package P3: the settings page has the step-up panel): right after the sign-in a token
/// is created; once the sign-in is older than the fresh window the creation answers 403 with the fresh-sign-in header and creates
/// nothing; a step-up with the owner's password makes it work again. Revoking needs no fresh sign-in.
/// </summary>
[TestFixture]
public class McpTokenFreshSignInApiTests
{
    private const string StepUpPath = "/api/session/step-up";

    private PenninoApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [Test]
    public async Task A_stale_sign_in_must_step_up_before_a_token_is_created()
    {
        var clock = new SettableClock(DateTimeOffset.UtcNow);
        _factory = new PenninoApiFactory(services: collection =>
        {
            collection.RemoveAll<TimeProvider>();
            collection.AddSingleton<TimeProvider>(clock);
        });
        using var owner = await _factory.CreateSignedInClientAsync();
        var (firstId, _) = await McpApi.CreateTokenAsync(owner, label: "fresh");

        clock.Advance(TimeSpan.FromMinutes(OwnerSessionDefaults.FreshMinutes + 1));
        var stale = await owner.PostAsJsonAsync(McpApi.TokensPath, new { label = "stale" });
        var listAfterRefusal = await owner.GetStringAsync(McpApi.TokensPath);
        var revoke = await owner.DeleteAsync($"{McpApi.TokensPath}/{firstId}");
        var stepUp = await owner.PostAsJsonAsync(StepUpPath, new { password = PenninoApiFactory.TestOwnerPassword });
        var again = await owner.PostAsJsonAsync(McpApi.TokensPath, new { label = "after step-up" });

        stale.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        stale.Headers.GetValues(KcFreshSignIn.HeaderName).ShouldBe([KcFreshSignIn.HeaderValue]);
        listAfterRefusal.ShouldNotContain("stale");
        revoke.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        stepUp.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        again.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Test]
    public async Task A_wrong_step_up_password_keeps_the_session_and_the_refusal()
    {
        var clock = new SettableClock(DateTimeOffset.UtcNow);
        _factory = new PenninoApiFactory(services: collection =>
        {
            collection.RemoveAll<TimeProvider>();
            collection.AddSingleton<TimeProvider>(clock);
        });
        using var owner = await _factory.CreateSignedInClientAsync();

        clock.Advance(TimeSpan.FromMinutes(OwnerSessionDefaults.FreshMinutes + 1));
        var wrong = await owner.PostAsJsonAsync(StepUpPath, new { password = "not the owner password" });
        var stillRefused = await owner.PostAsJsonAsync(McpApi.TokensPath, new { label = "x" });
        var list = await owner.GetAsync(McpApi.TokensPath);

        wrong.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        stillRefused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        list.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private sealed class SettableClock(DateTimeOffset start) : TimeProvider
    {
        private DateTimeOffset _now = start;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;
    }
}

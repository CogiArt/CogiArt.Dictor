// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Infrastructure.Security;
using Klacks.Pennino.Tests.Integration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// The identity ping of the desktop shell: the API writes a fresh secret file at start and proves it knows the secret with an
/// HMAC-SHA256 of the caller's nonce; only loopback callers get an answer, only a 64-hex-digit nonce is taken. The busy check
/// answers whether a writing round runs, also to loopback callers only.
/// </summary>
[TestFixture]
public class InstancePingTests
{
    private const string PingPath = "/api/instance/ping?nonce=";
    private const string BusyPath = "/api/instance/busy";

    [OneTimeSetUp]
    public Task OneTimeSetUp() => TestDatabase.ResetAsync();

    [Test]
    public async Task The_proof_is_the_hmac_of_the_nonce_under_the_secret_in_the_file()
    {
        using var factory = new PenninoApiFactory(services: RemoteAddress(IPAddress.Loopback));
        using var client = factory.CreateClient();
        var nonce = RandomNumberGenerator.GetBytes(InstanceSecret.NonceBytes);

        var response = await client.GetAsync(PingPath + Convert.ToHexStringLower(nonce));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var secret = Convert.FromHexString(await File.ReadAllTextAsync(factory.InstanceSecretPath));
        secret.Length.ShouldBe(32);
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("proof").GetString()
            .ShouldBe(Convert.ToHexStringLower(HMACSHA256.HashData(secret, nonce)));
    }

    [Test]
    public async Task The_secret_file_grants_access_to_the_current_user_only()
    {
        using var factory = new PenninoApiFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/api/session");
        if (!OperatingSystem.IsWindows())
        {
            Assert.Ignore("The access list is set on Windows only.");
            return;
        }

        var rules = new FileInfo(factory.InstanceSecretPath).GetAccessControl()
            .GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier))
            .Cast<FileSystemAccessRule>()
            .ToList();

        var current = WindowsIdentity.GetCurrent().User!.Value;
        rules.Count.ShouldBe(1);
        rules[0].IdentityReference.Value.ShouldBe(current);
        rules[0].IsInherited.ShouldBeFalse();
    }

    [TestCase("")]
    [TestCase("abc")]
    [TestCase("zz00000000000000000000000000000000000000000000000000000000000000")]
    [TestCase("000000000000000000000000000000000000000000000000000000000000000000")]
    public async Task A_malformed_nonce_is_400(string nonce)
    {
        using var factory = new PenninoApiFactory(services: RemoteAddress(IPAddress.Loopback));
        using var client = factory.CreateClient();

        (await client.GetAsync(PingPath + nonce)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task A_caller_that_is_not_on_this_computer_gets_404()
    {
        using var factory = new PenninoApiFactory(services: RemoteAddress(IPAddress.Parse("192.168.1.20")));
        using var client = factory.CreateClient();

        (await client.GetAsync(PingPath + new string('a', 64))).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task Busy_is_true_only_while_a_round_runs()
    {
        using var factory = new PenninoApiFactory(services: RemoteAddress(IPAddress.Loopback));
        using var client = factory.CreateClient();
        var rounds = factory.Services.GetRequiredService<RunningRounds>();

        (await ReadBusyAsync(client)).ShouldBeFalse();
        rounds.Begin();
        try
        {
            (await ReadBusyAsync(client)).ShouldBeTrue();
        }
        finally
        {
            rounds.End();
        }

        (await ReadBusyAsync(client)).ShouldBeFalse();
    }

    [Test]
    public async Task A_real_round_counts_as_running_while_it_runs_and_not_after()
    {
        PenninoApiFactory? factory = null;
        var converter = new ProbingPreviewConverter(() => factory!.Services.GetRequiredService<RunningRounds>().Any);
        factory = new PenninoApiFactory(services: OrderApi.Preview(converter));
        using var owned = factory;
        using var client = await factory.CreateSignedInClientAsync();

        await OrderApi.CreateDraftAsync(client, "Protokoll Sitzung\n\nText", "note");

        converter.Observed.ShouldNotBeEmpty();
        converter.Observed.ShouldAllBe(running => running);
        factory.Services.GetRequiredService<RunningRounds>().Any.ShouldBeFalse();
    }

    [Test]
    public async Task Busy_answers_404_to_a_caller_that_is_not_on_this_computer()
    {
        using var factory = new PenninoApiFactory(services: RemoteAddress(IPAddress.Parse("192.168.1.20")));
        using var client = factory.CreateClient();

        (await client.GetAsync(BusyPath)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [TestCase("X-Forwarded-For", "203.0.113.7")]
    [TestCase("Forwarded", "for=203.0.113.7")]
    [TestCase("X-Real-IP", "203.0.113.7")]
    public async Task A_loopback_peer_with_a_proxy_header_gets_404_from_ping_and_busy(string header, string value)
    {
        using var factory = new PenninoApiFactory(services: RemoteAddress(IPAddress.Loopback));
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.TryAddWithoutValidation(header, value).ShouldBeTrue();

        (await client.GetAsync(PingPath + new string('a', 64))).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.GetAsync(BusyPath)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static async Task<bool> ReadBusyAsync(HttpClient client)
    {
        var response = await client.GetAsync(BusyPath);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("busy").GetBoolean();
    }

    private static Action<IServiceCollection> RemoteAddress(IPAddress address) =>
        services => services.AddSingleton<IStartupFilter>(new RemoteAddressFilter(address));
}

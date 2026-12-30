// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CogiArt.Common.Api.AppLink.SignIn.Emergency;
using CogiArt.Common.Api.Auth;
using CogiArt.Common.Api.Auth.SignInLog;
using CogiArt.Common.Api.Auth.Maintenance;
using CogiArt.Common.Api.Core.Notices;
using CogiArt.Dictor.Tests.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>Dictor takes the owner notices of the library: what they do in general is tested there.</summary>
[TestFixture]
public class OwnerNoticesApiTests
{
    private const string Route = "/api/session/notices";
    private const string SeenRoute = Route + "/seen";
    private const string OnceRoute = "/api/app-link/sign-in/once";
    private const string SignInAtHouseKey = "Auth:SignInAtHouse";
    private const string UrlsKey = "urls";
    private const string OwnAddress = "http://127.0.0.1:5090";
    private const string Provider = "Example AI";
    private const string RestrictAllSessions = "UPDATE owner_session SET recovery_restricted = true";

    private DictorApiFactory _factory = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _factory = new DictorApiFactory();
    }

    [TearDown]
    public void TearDown() => _factory.Dispose();

    [Test]
    public async Task A_changed_ai_address_is_shown_until_the_owner_has_seen_it()
    {
        using var client = await _factory.CreateSignedInClientAsync();
        await TellAsync();

        var notice = (await OpenAsync(client)).ShouldHaveSingleItem();
        notice.GetProperty("kind").GetString().ShouldBe(nameof(OwnerSecurityNoticeKind.AiAddressChanged));
        notice.GetProperty("name").GetString().ShouldBe(Provider);
        (await client.PostAsJsonAsync(SeenRoute, new { ids = new[] { notice.GetProperty("id").GetGuid() } }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await OpenAsync(client)).ShouldBeEmpty();
    }

    [Test]
    public async Task A_recovery_session_reads_and_marks_nothing_and_a_stranger_does_neither()
    {
        using var client = await _factory.CreateSignedInClientAsync();
        await TellAsync();
        await using (var context = TestDatabase.CreateContext())
        {
            await context.Database.ExecuteSqlRawAsync(RestrictAllSessions);
        }

        var id = (await OpenAsync(client)).ShouldHaveSingleItem().GetProperty("id").GetGuid();
        (await client.PostAsJsonAsync(SeenRoute, new { ids = new[] { id } })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await OpenAsync(client)).Count.ShouldBe(1);

        using var stranger = _factory.CreateGuardedClient(allowAutoRedirect: false);
        (await stranger.GetAsync(Route)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task A_session_with_fewer_rights_reads_the_notices_and_marks_none()
    {
        using var owner = await _factory.CreateSignedInClientAsync();
        using var atHouse = new DictorApiFactory(
            settings: new Dictionary<string, string?> { [SignInAtHouseKey] = "true", [UrlsKey] = OwnAddress });
        using var client = await OpenRestrictedSessionAsync(atHouse);

        var notices = await OpenAsync(client);
        notices.Select(notice => notice.GetProperty("kind").GetString()).ShouldBe(
            [nameof(OwnerSecurityNoticeKind.EmergencyLinkCreated), nameof(OwnerSecurityNoticeKind.EmergencyLinkUsed)],
            ignoreOrder: true);
        var ids = notices.Select(notice => notice.GetProperty("id").GetGuid()).ToArray();

        var refused = await client.PostAsJsonAsync(SeenRoute, new { ids });

        refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        refused.Headers.GetValues(KcRecoveryRestriction.HeaderName).ShouldBe([KcRecoveryRestriction.HeaderValue]);
        (await OpenAsync(client)).Count.ShouldBe(ids.Length);
        (await owner.PostAsJsonAsync(SeenRoute, new { ids })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await OpenAsync(owner)).ShouldBeEmpty();
    }

    [Test]
    public async Task The_owner_reset_keeps_the_open_notices_for_the_next_owner()
    {
        using var before = await _factory.CreateSignedInClientAsync();
        await TellAsync();

        (await KcOwnerCommandLine.RunAsync(_factory.Services, ["--reset-owner", "--confirm"], TextWriter.Null, TextWriter.Null)).ShouldBe(0);

        (await before.GetAsync(Route)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var next = await _factory.CreateSignedInClientAsync();
        (await OpenAsync(next)).ShouldHaveSingleItem().GetProperty("name").GetString().ShouldBe(Provider);
    }

    [Test]
    public async Task A_shorter_keeping_time_marked_as_seen_stays_in_the_sign_in_log_with_its_days_and_time()
    {
        using var client = await _factory.CreateSignedInClientAsync();
        var happened = new DateTime(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc);
        var id = Guid.NewGuid();
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<IOwnerSecurityNotices>()
                .NoticeAsync(id, OwnerSecurityNoticeKind.ConversationRetentionShortened, "30", happened);
        }

        (await client.PostAsJsonAsync(SeenRoute, new { ids = new[] { id } })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await using var reading = _factory.Services.CreateAsyncScope();
        var log = await reading.ServiceProvider.GetRequiredService<ISignInEventRepository>().ListAsync(1, 50, CancellationToken.None);
        log.Items.ShouldContain(entry =>
            entry.Kind == (SignInEventKind)((int)SignInEventKind.ShorterRetentionRead + 30) && entry.OccurredUtc == happened);
    }

    private static async Task<HttpClient> OpenRestrictedSessionAsync(DictorApiFactory factory)
    {
        var client = factory.CreateGuardedClient(baseAddress: new Uri(OwnAddress));
        var address = string.Empty;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var creation = scope.ServiceProvider.GetRequiredService<EmergencyLinkCreation>();
            (await creation.RefusalAsync()).ShouldBeNull();
            await creation.CreateAsync(value =>
            {
                address = value;
                return Task.CompletedTask;
            });
        }

        var once = address[(address.IndexOf(EmergencyLinkRules.Fragment, StringComparison.Ordinal) + EmergencyLinkRules.Fragment.Length)..];
        (await client.PostAsJsonAsync(OnceRoute, new { value = once })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        return client;
    }

    private static async Task<List<JsonElement>> OpenAsync(HttpClient client) =>
        [.. (await client.GetFromJsonAsync<JsonElement>(Route)).GetProperty("notices").EnumerateArray()];

    private async Task TellAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        (await scope.ServiceProvider.GetRequiredService<OwnerSecurityNotifier>()
            .TellAsync(Guid.NewGuid(), OwnerSecurityNoticeKind.AiAddressChanged, Provider)).ShouldBeTrue();
    }
}

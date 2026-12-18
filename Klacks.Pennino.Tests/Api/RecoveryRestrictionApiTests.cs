// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using Klacks.Common.Api.Auth;
using Klacks.Pennino.Api.Presentation.Security;
using Klacks.Pennino.Tests.Integration;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// The recovery restriction on Pennino's own controllers (package P2 of the server-mode plan): a session the Auth area marked as opened
/// with a recovery code (<c>owner_session.recovery_restricted</c>) may read and do normal work (new order, answer, fill in placeholders),
/// but release, discard and the owner's details are refused with 403 and <c>X-Kc-Restricted: recovery</c>, as the library answers on its
/// own routes. An unrestricted session is not affected. The guard lists the controller actions a restricted session may use; a new
/// action is refused to it until it is marked and listed here.
/// </summary>
[TestFixture]
public class RecoveryRestrictionApiTests
{
    private const string RestrictAllSessions = "UPDATE owner_session SET recovery_restricted = true";
    private const string AnyDraft = "00000000-0000-0000-0000-000000000001";
    private const string ProfilePath = "/api/settings/profile";

    private static readonly string[] AllowedActions =
    [
        "GET api/drafts/{id:guid}",
        "GET api/drafts/{id:guid}/preview.pdf",
        "GET api/filings",
        "GET api/filings/{id:guid}/download",
        "GET api/orders",
        "GET api/orders/{id:guid}",
        "GET api/settings/profile",
        "GET api/templates",
        "POST api/drafts/{id:guid}/placeholders",
        "POST api/orders",
        "POST api/orders/{id:guid}/messages",
    ];

    private PenninoApiFactory _factory = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _factory = new PenninoApiFactory(services: OrderApi.Preview(new StubPreviewConverter()));
    }

    [TearDown]
    public void TearDown() => _factory.Dispose();

    [Test]
    public async Task A_restricted_session_reads_and_works_but_cannot_release_discard_or_change_the_details()
    {
        using var client = await _factory.CreateSignedInClientAsync();
        await RestrictAsync();

        var orders = await client.GetAsync("/api/orders");
        var profile = await client.GetAsync(ProfilePath);
        var release = await client.PostAsJsonAsync($"/api/drafts/{AnyDraft}/release", new { sha256 = new string('a', 64) });
        var discard = await client.PostAsync($"/api/drafts/{AnyDraft}/discard", null);
        var details = await client.PutAsJsonAsync(ProfilePath, new { language = "de" });
        var tokens = await client.PostAsJsonAsync("/api/mcp/tokens", new { label = "x" });

        orders.StatusCode.ShouldBe(HttpStatusCode.OK);
        profile.StatusCode.ShouldBe(HttpStatusCode.OK);
        foreach (var refused in new[] { release, discard, details, tokens })
        {
            refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            refused.Headers.GetValues(KcRecoveryRestriction.HeaderName).ShouldBe([KcRecoveryRestriction.HeaderValue]);
        }
    }

    [Test]
    public async Task An_unrestricted_session_is_not_refused()
    {
        using var client = await _factory.CreateSignedInClientAsync();

        var details = await client.PutAsJsonAsync(ProfilePath, new { language = "de" });
        var discard = await client.PostAsync($"/api/drafts/{AnyDraft}/discard", null);

        details.StatusCode.ShouldBe(HttpStatusCode.OK);
        discard.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        discard.Headers.Contains(KcRecoveryRestriction.HeaderName).ShouldBeFalse();
    }

    [Test]
    public void Only_the_listed_controller_actions_are_open_to_a_restricted_session()
    {
        var actions = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<ControllerActionDescriptor>() is not null)
            .Where(endpoint => endpoint.Metadata.GetMetadata<AllowRecoveryRestrictedSessionAttribute>() is not null)
            .Select(KcRecoveryRestriction.RouteKey)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

        actions.ShouldBe(AllowedActions);
    }

    private static async Task RestrictAsync()
    {
        await using var context = TestDatabase.CreateContext();
        (await context.Database.ExecuteSqlRawAsync(RestrictAllSessions)).ShouldBeGreaterThan(0);
    }
}

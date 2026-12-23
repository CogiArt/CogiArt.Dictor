// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using CogiArt.Dictor.Tests.Integration;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// The shared sign-in of CogiArt.Common as Dictor maps it: start and finish are anonymous, so the request guard is what keeps a
/// foreign page from them, and without a link no attempt is opened.
/// </summary>
[TestFixture]
public class SignInLinkedApiTests
{
    private const string StartPath = "/api/app-link/sign-in/start";
    private const string FinishPath = "/api/app-link/sign-in/finish";
    private const string FetchSiteHeader = "Sec-Fetch-Site";

    private DictorApiFactory _factory = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _factory = new DictorApiFactory();
    }

    [TearDown]
    public void TearDown() => _factory.Dispose();

    [TestCase(StartPath)]
    [TestCase(FinishPath)]
    public async Task Without_the_request_header_the_call_is_refused_also_without_a_session(string path)
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(path, new { });

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [TestCase(StartPath)]
    [TestCase(FinishPath)]
    public async Task A_cross_site_call_is_refused(string path)
    {
        using var client = _factory.CreateGuardedClient();
        client.DefaultRequestHeaders.Add(FetchSiteHeader, "cross-site");

        var response = await client.PostAsJsonAsync(path, new { });

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task Without_a_link_start_opens_nothing_and_never_answers_401()
    {
        using var client = _factory.CreateGuardedClient();

        var response = await client.PostAsync(StartPath, null);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        (await response.Content.ReadAsStringAsync()).ShouldContain("reason");
    }
}

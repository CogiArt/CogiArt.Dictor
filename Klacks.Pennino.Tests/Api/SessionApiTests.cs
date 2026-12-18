// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Klacks.Pennino.Api.Presentation.Constants;
using Klacks.Pennino.Tests.Integration;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Net.Http.Headers;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

[TestFixture]
public class SessionApiTests
{
    private const string SessionPath = "/api/session";
    private const string SetupPath = "/api/session/setup";
    private const string LoginPath = "/api/session/login";
    private const string LogoutPath = "/api/session/logout";
    private const string ProtectedPath = "/api/drafts";
    private const string SetCookieHeader = "Set-Cookie";
    private const string CookieHeader = "Cookie";

    private PenninoApiFactory _factory = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _factory = new PenninoApiFactory();
    }

    [TearDown]
    public async Task TearDown()
    {
        _factory.Dispose();
        await TestDatabase.RemoveOwnerAsync();
    }

    [Test]
    public async Task The_state_says_setup_required_before_the_setup_and_asks_for_no_code_in_the_local_mode()
    {
        using var client = _factory.CreateGuardedClient();

        var state = JsonDocument.Parse(await client.GetStringAsync(SessionPath)).RootElement;

        state.GetProperty("state").GetString().ShouldBe("SetupRequired");
        state.GetProperty("setupCodeRequired").GetBoolean().ShouldBeFalse();
        state.GetProperty("secondFactorRequired").GetBoolean().ShouldBeFalse();
        state.GetProperty("serverMode").GetBoolean().ShouldBeFalse();
    }

    [Test]
    public async Task An_owner_without_an_authenticator_signs_in_with_the_password_alone()
    {
        await SetUpOwnerAsync();
        using var client = _factory.CreateGuardedClient();

        var before = JsonDocument.Parse(await client.GetStringAsync(SessionPath)).RootElement;
        var response = await client.PostAsJsonAsync(LoginPath, new { password = PenninoApiFactory.TestOwnerPassword });
        var after = JsonDocument.Parse(await client.GetStringAsync(SessionPath)).RootElement;

        before.GetProperty("state").GetString().ShouldBe("SignedOut");
        before.GetProperty("secondFactorRequired").GetBoolean().ShouldBeFalse();
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        after.GetProperty("state").GetString().ShouldBe("SignedIn");
    }

    [Test]
    public async Task The_setup_works_once_and_answers_409_the_second_time()
    {
        using var client = _factory.CreateGuardedClient();

        var first = await client.PostAsJsonAsync(SetupPath, new { password = PenninoApiFactory.TestOwnerPassword });
        var second = await client.PostAsJsonAsync(SetupPath, new { password = "another-password-of-length" });

        first.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var state = JsonDocument.Parse(await client.GetStringAsync(SessionPath)).RootElement;
        state.GetProperty("state").GetString().ShouldBe("SignedIn");
    }

    [TestCase("short")]
    [TestCase("eleven-char")]
    public async Task A_setup_password_shorter_than_twelve_characters_is_400(string password)
    {
        using var client = _factory.CreateGuardedClient();

        var response = await client.PostAsJsonAsync(SetupPath, new { password });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task A_setup_password_longer_than_128_characters_is_400()
    {
        using var client = _factory.CreateGuardedClient();

        var response = await client.PostAsJsonAsync(SetupPath, new { password = new string('x', 129) });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task A_wrong_password_is_401_and_sets_no_cookie()
    {
        await SetUpOwnerAsync();
        using var client = _factory.CreateGuardedClient();

        var response = await client.PostAsJsonAsync(LoginPath, new { password = "this-is-not-the-password" });

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.Contains(SetCookieHeader).ShouldBeFalse();
    }

    [Test]
    public async Task After_five_wrong_passwords_the_sign_in_is_braked_for_fifteen_minutes_even_for_the_right_one()
    {
        await SetUpOwnerAsync();
        using var client = _factory.CreateGuardedClient();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            (await client.PostAsJsonAsync(LoginPath, new { password = "this-is-not-the-password" })).StatusCode
                .ShouldBe(HttpStatusCode.Unauthorized);
        }

        var braked = await client.PostAsJsonAsync(LoginPath, new { password = PenninoApiFactory.TestOwnerPassword });

        braked.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        braked.Headers.RetryAfter!.Delta!.Value.ShouldBeInRange(TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15));
        braked.Headers.Contains(SetCookieHeader).ShouldBeFalse();
    }

    [Test]
    public async Task A_login_before_the_setup_is_409()
    {
        using var client = _factory.CreateGuardedClient();

        var response = await client.PostAsJsonAsync(LoginPath, new { password = PenninoApiFactory.TestOwnerPassword });

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Test]
    public async Task A_right_password_sets_an_http_only_strict_session_cookie()
    {
        await SetUpOwnerAsync();
        using var client = _factory.CreateGuardedClient();

        var response = await client.PostAsJsonAsync(LoginPath, new { password = PenninoApiFactory.TestOwnerPassword });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var cookie = response.Headers.GetValues(SetCookieHeader).Single(value => value.StartsWith(SessionCookie.Name + "=", StringComparison.Ordinal));
        var attributes = cookie.Split(';', StringSplitOptions.TrimEntries).Skip(1).ToList();
        attributes.ShouldContain("httponly", StringComparer.OrdinalIgnoreCase);
        attributes.ShouldContain("samesite=strict", StringComparer.OrdinalIgnoreCase);
        attributes.ShouldContain("path=/", StringComparer.OrdinalIgnoreCase);
    }

    [Test]
    public async Task A_protected_route_is_401_without_a_session()
    {
        using var client = _factory.CreateGuardedClient(allowAutoRedirect: false);

        var response = await client.GetAsync(ProtectedPath);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.Location.ShouldBeNull();
    }

    [Test]
    public async Task A_protected_route_passes_the_session_check_once_signed_in()
    {
        using var client = await _factory.CreateSignedInClientAsync();

        var response = await client.GetAsync(ProtectedPath);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task A_write_without_the_request_header_is_403()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(SetupPath, new { password = PenninoApiFactory.TestOwnerPassword });

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        JsonDocument.Parse(await client.GetStringAsync(SessionPath)).RootElement.GetProperty("state").GetString().ShouldBe("SetupRequired");
    }

    [Test]
    public async Task A_cross_site_write_is_403_even_with_the_request_header()
    {
        using var client = _factory.CreateGuardedClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, SetupPath)
        {
            Content = JsonContent.Create(new { password = PenninoApiFactory.TestOwnerPassword }),
        };
        request.Headers.Add(RequestGuardHeaders.FetchSiteHeaderName, RequestGuardHeaders.CrossSiteValue);

        var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task A_logout_ends_the_session_on_the_server_so_a_copied_cookie_is_refused()
    {
        await SetUpOwnerAsync();
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        client.DefaultRequestHeaders.Add(RequestGuardHeaders.RequiredHeaderName, RequestGuardHeaders.RequiredHeaderValue);
        client.DefaultRequestHeaders.Add(HeaderNames.Origin, client.BaseAddress!.GetLeftPart(UriPartial.Authority));
        var login = await client.PostAsJsonAsync(LoginPath, new { password = PenninoApiFactory.TestOwnerPassword });
        var cookie = login.Headers.GetValues(SetCookieHeader)
            .Single(value => value.StartsWith(SessionCookie.Name + "=", StringComparison.Ordinal))
            .Split(';')[0];

        var before = await SendWithCookieAsync(client, HttpMethod.Get, ProtectedPath, cookie);
        var logout = await SendWithCookieAsync(client, HttpMethod.Post, LogoutPath, cookie);
        var after = await SendWithCookieAsync(client, HttpMethod.Get, ProtectedPath, cookie);

        before.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        logout.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        after.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static Task<HttpResponseMessage> SendWithCookieAsync(HttpClient client, HttpMethod method, string path, string cookie)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add(CookieHeader, cookie);
        return client.SendAsync(request);
    }

    private async Task SetUpOwnerAsync()
    {
        using var client = _factory.CreateGuardedClient();
        var response = await client.PostAsJsonAsync(SetupPath, new { password = PenninoApiFactory.TestOwnerPassword });
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }
}

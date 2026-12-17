// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Presentation.Mcp;
using Klacks.Pennino.Tests.Integration;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// The gate and the sign-in of <c>/mcp</c> on the real application: other methods 405 with <c>Allow: POST</c> on every MCP path form
/// (never the UI), a body over the limit 413, any <c>Origin</c> 403 (also with a valid token), a POST without the request header passes
/// the request guard but not the sign-in (401 with the bearer challenge, also for a malformed, unknown, revoked or doubled header), a
/// POST to another MCP path form still needs the request header, every answer carries <c>Cache-Control: no-store</c>, and the call
/// limit per token gives 429.
/// </summary>
[TestFixture]
public class McpGateTests
{
    private const string ListBody = """{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}}""";

    private PenninoApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [TestCase("GET", "/mcp")]
    [TestCase("GET", "/MCP")]
    [TestCase("GET", "/mcp/")]
    [TestCase("DELETE", "/mcp")]
    [TestCase("PUT", "/mcp")]
    public async Task Other_methods_are_405_and_never_the_ui(string method, string path)
    {
        using var client = await StartAsync();

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));

        response.StatusCode.ShouldBe(HttpStatusCode.MethodNotAllowed);
        response.Content.Headers.Allow.ShouldBe(["POST"]);
        response.Headers.CacheControl!.NoStore.ShouldBeTrue();
    }

    [Test]
    public async Task A_body_over_the_limit_is_413()
    {
        using var client = await StartAsync();

        var response = await client.SendAsync(McpApi.RawPost("x", new string('a', McpDefaults.MaxRequestBodyBytes + 1)));

        response.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
    }

    [Test]
    public async Task An_origin_header_is_403_even_with_a_valid_token()
    {
        using var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        using var tool = _factory!.CreateClient();
        var request = McpApi.RawPost(key, ListBody);
        request.Headers.TryAddWithoutValidation("Origin", "http://127.0.0.1:5090");

        (await tool.SendAsync(request)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [TestCase("Bearer pennino_mcp_short")]
    [TestCase("Basic abc")]
    [TestCase("Bearer pennino_mcp_AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    [TestCase("")]
    public async Task A_wrong_token_is_401_with_the_bearer_challenge_and_no_body(string authorization)
    {
        using var owner = await StartAsync();
        using var tool = _factory!.CreateClient();
        var request = McpApi.RawPost("x", ListBody);
        request.Headers.Remove("Authorization");
        if (authorization.Length > 0)
        {
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
        }

        var response = await tool.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.WwwAuthenticate.ToString().ShouldBe(McpRoutes.BearerChallenge);
        (await response.Content.ReadAsStringAsync()).ShouldBeEmpty();
    }

    [Test]
    public async Task A_revoked_or_doubled_token_is_401_and_a_valid_one_needs_no_request_header()
    {
        using var owner = await StartAsync();
        var (id, key) = await McpApi.CreateTokenAsync(owner);
        using var tool = _factory!.CreateClient();

        (await tool.SendAsync(McpApi.RawPost(key, ListBody))).StatusCode.ShouldBe(HttpStatusCode.OK);
        var doubled = McpApi.RawPost(key, ListBody);
        doubled.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key);
        (await tool.SendAsync(doubled)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await owner.DeleteAsync($"{McpApi.TokensPath}/{id}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await tool.SendAsync(McpApi.RawPost(key, ListBody))).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task A_post_to_another_mcp_path_form_needs_the_request_header()
    {
        using var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        using var tool = _factory!.CreateClient();

        (await tool.SendAsync(McpApi.RawPost(key, ListBody, "/MCP"))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task A_body_that_is_not_json_is_answered_by_the_token_scheme()
    {
        using var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        using var tool = _factory!.CreateClient();
        var plain = McpApi.RawPost(key, ListBody);
        plain.Content = new StringContent(ListBody);
        var anonymous = McpApi.RawPost(key, ListBody);
        anonymous.Content = new StringContent(ListBody);
        anonymous.Headers.Remove("Authorization");

        (await tool.SendAsync(plain)).StatusCode.ShouldBe(HttpStatusCode.UnsupportedMediaType);
        (await owner.SendAsync(anonymous)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task The_call_limit_per_token_gives_429()
    {
        using var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        using var tool = _factory!.CreateClient();

        for (var call = 0; call < McpDefaults.CallsPerMinute; call++)
        {
            (await tool.SendAsync(McpApi.RawPost(key, ListBody))).StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        (await tool.SendAsync(McpApi.RawPost(key, ListBody))).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    private async Task<HttpClient> StartAsync()
    {
        _factory = new PenninoApiFactory();
        return await _factory.CreateSignedInClientAsync();
    }
}

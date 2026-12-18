// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Runtime.CompilerServices;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Common.Api.Mcp;
using Klacks.Common.Api.Mcp.Auth;
using Klacks.Pennino.Tests.Integration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// The MCP area of Klacks.Common on <c>/mcp</c> of the real application: other methods 405 with <c>Allow: POST</c> on every MCP path
/// form, with or without the session (never the UI; since 87c8209 the library's 405/415 endpoint is anonymous, so the app's fallback
/// policy no longer answers it 401), a body over the limit 413 once the token signed in (an unsigned one is 401 before
/// any body is read), any <c>Origin</c> 403 (also with a valid token), a POST without the request header passes the request guard but
/// not the sign-in (401 with the bearer challenge, also for a malformed, unknown, revoked or doubled header), a POST to another MCP path
/// form still needs the request header, every answer carries <c>Cache-Control: no-store</c>, and the call limit per token gives 429.
/// A body that is not JSON matches only the library's anonymous endpoint, which answers 415 with or without a token, before any sign-in
/// and without the brake counting it. Once a client's window of failed sign-ins is full, the sign-in answers 429 before any lookup, and a valid token of the
/// same address waits too (locally every tool shares one address). A JSON-RPC batch (an array) is
/// refused with 400 by the SDK itself (ModelContextProtocol.AspNetCore 2.4.0 reads one message per POST), so one POST is one call.
/// </summary>
[TestFixture]
public class McpGateTests
{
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
    public async Task A_body_over_the_limit_is_413_after_the_sign_in()
    {
        using var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        using var tool = _factory!.CreateClient();
        var oversized = new string('a', KcMcpOptions.DefaultMaxRequestBodyBytes + 1);

        (await tool.SendAsync(McpApi.RawPost(key, oversized))).StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
        (await tool.SendAsync(McpApi.RawPost("x", oversized))).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task An_origin_header_is_403_even_with_a_valid_token()
    {
        using var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        using var tool = _factory!.CreateClient();
        var request = McpApi.RawPost(key, McpApi.ListBody);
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
        var request = McpApi.RawPost("x", McpApi.ListBody);
        request.Headers.Remove("Authorization");
        if (authorization.Length > 0)
        {
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
        }

        var response = await tool.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.WwwAuthenticate.ToString().ShouldBe(KcMcpAuthentication.BearerScheme);
        (await response.Content.ReadAsStringAsync()).ShouldBeEmpty();
    }

    [Test]
    public async Task A_revoked_or_doubled_token_is_401_and_a_valid_one_needs_no_request_header()
    {
        using var owner = await StartAsync();
        var (id, key) = await McpApi.CreateTokenAsync(owner);
        using var tool = _factory!.CreateClient();

        (await tool.SendAsync(McpApi.RawPost(key, McpApi.ListBody))).StatusCode.ShouldBe(HttpStatusCode.OK);
        var doubled = McpApi.RawPost(key, McpApi.ListBody);
        doubled.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key);
        (await tool.SendAsync(doubled)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await owner.DeleteAsync($"{McpApi.TokensPath}/{id}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await tool.SendAsync(McpApi.RawPost(key, McpApi.ListBody))).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task A_post_to_another_mcp_path_form_needs_the_request_header()
    {
        using var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        using var tool = _factory!.CreateClient();

        (await tool.SendAsync(McpApi.RawPost(key, McpApi.ListBody, "/MCP"))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task A_body_that_is_not_json_never_reaches_the_server_and_is_not_counted()
    {
        using var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        using var tool = _factory!.CreateClient();
        var plain = McpApi.RawPost(key, McpApi.ListBody);
        plain.Content = new StringContent(McpApi.ListBody);
        var anonymous = McpApi.RawPost(key, McpApi.ListBody);
        anonymous.Content = new StringContent(McpApi.ListBody);
        anonymous.Headers.Remove("Authorization");

        (await tool.SendAsync(plain)).StatusCode.ShouldBe(HttpStatusCode.UnsupportedMediaType);
        (await tool.SendAsync(anonymous)).StatusCode.ShouldBe(HttpStatusCode.UnsupportedMediaType);
        (await tool.SendAsync(McpApi.RawPost(key, McpApi.ListBody))).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task The_call_limit_per_token_gives_429()
    {
        using var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        using var tool = _factory!.CreateClient();

        for (var call = 0; call < KcMcpLimits.DefaultCallsPerToken; call++)
        {
            (await tool.SendAsync(McpApi.RawPost(key, McpApi.ListBody))).StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        (await tool.SendAsync(McpApi.RawPost(key, McpApi.ListBody))).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [Test]
    public async Task A_full_failure_window_is_429_before_the_sign_in_and_costs_no_lookup()
    {
        var lookups = new StrongBox<int>();
        using var owner = await StartAsync(CountingTokenRepository.Register(lookups));
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        using var tool = _factory!.CreateClient();
        (await tool.SendAsync(McpApi.RawPost(key, McpApi.ListBody))).StatusCode.ShouldBe(HttpStatusCode.OK);
        var unknown = McpDefaults.TokenPrefix + new string('A', 43);

        for (var attempt = 0; attempt < KcMcpLimits.DefaultFailedSignInsPerAddress; attempt++)
        {
            (await tool.SendAsync(McpApi.RawPost(unknown, McpApi.ListBody))).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        (await tool.SendAsync(McpApi.RawPost(unknown, McpApi.ListBody))).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        var before = lookups.Value;
        var notJson = McpApi.RawPost(key, McpApi.ListBody);
        notJson.Content = new StringContent(McpApi.ListBody);

        (await tool.SendAsync(McpApi.RawPost(unknown, McpApi.ListBody))).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await tool.SendAsync(McpApi.RawPost(key, McpApi.ListBody))).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await tool.SendAsync(notJson)).StatusCode.ShouldBe(HttpStatusCode.UnsupportedMediaType);
        lookups.Value.ShouldBe(before);
    }

    [Test]
    public async Task A_json_rpc_batch_is_400_so_the_call_limit_counts_every_message()
    {
        using var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        using var tool = _factory!.CreateClient();
        var batch = "[" + McpApi.ListBody + "," + McpApi.ListBody.Replace("\"id\":1", "\"id\":2") + "]";

        var response = await tool.SendAsync(McpApi.RawPost(key, batch));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("-32600");
    }

    private async Task<HttpClient> StartAsync(Action<IServiceCollection>? services = null)
    {
        _factory = new PenninoApiFactory(services: services);
        return await _factory.CreateSignedInClientAsync();
    }
}

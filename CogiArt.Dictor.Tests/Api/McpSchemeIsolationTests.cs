// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Text.RegularExpressions;
using CogiArt.Common.Api.Mcp;
using CogiArt.Common.Api.Mcp.Auth;
using CogiArt.Common.Api.Mcp.Endpoints;
using CogiArt.Dictor.Tests.Integration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// The MCP token and the owner session never stand in for each other: a valid MCP token (no cookie, with the request header so the
/// request guard lets writes through) gets 401 on every endpoint that needs the session, the same sweep as
/// <c>AnonymousEndpointGuardTests</c>, release and settings routes included (the LLM routes of CogiArt.Common among them); and a signed-in owner session gets 401 on <c>/mcp</c>, with
/// or without a bearer header of another kind. The sweep leaves out the MCP route itself (its token endpoint and the library's 405
/// endpoint for other methods there). One factory per test keeps the failure brake of the shared test address apart.
/// </summary>
[TestFixture]
public partial class McpSchemeIsolationTests
{
    private const string AnyMethod = "*";
    private const string RouteValue = "00000000-0000-0000-0000-000000000001";
    private const string InitializeBody = """{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}}""";

    private DictorApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [Test]
    public async Task A_valid_mcp_token_gets_401_on_every_endpoint_but_mcp()
    {
        _factory = new DictorApiFactory();
        string key;
        using (var owner = await _factory.CreateSignedInClientAsync())
        {
            (_, key) = await McpApi.CreateTokenAsync(owner);
        }

        using var tokenClient = _factory.CreateGuardedClient(allowAutoRedirect: false);
        tokenClient.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", "Bearer " + key);
        var endpoints = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
            .Where(endpoint => endpoint.Metadata.GetMetadata<McpEndpointMetadata>() is null)
            .Where(endpoint => !string.Equals('/' + endpoint.RoutePattern.RawText!.TrimStart('/'), KcMcpOptions.DefaultRoute, StringComparison.Ordinal))
            .ToList();
        endpoints.ShouldNotBeEmpty();
        var checkedRoutes = new List<string>();

        foreach (var endpoint in endpoints)
        {
            foreach (var method in Methods(endpoint))
            {
                var path = "/" + RouteParameter().Replace(endpoint.RoutePattern.RawText!.TrimStart('/'), RouteValue);
                var response = await tokenClient.SendAsync(new HttpRequestMessage(method == AnyMethod ? HttpMethod.Get : new HttpMethod(method), path));

                response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, $"{method} {path}");
                checkedRoutes.Add($"{method} {path}");
            }
        }

        checkedRoutes.ShouldContain($"POST /api/drafts/{RouteValue}/release");
        checkedRoutes.ShouldContain($"PUT /api/llm/providers/{RouteValue}");
        checkedRoutes.ShouldContain("GET /api/llm/providers");
        checkedRoutes.ShouldContain($"PUT /api/llm/tasks/{RouteValue}");
        checkedRoutes.ShouldContain("GET /api/mcp/tokens");
        checkedRoutes.ShouldContain("GET /api/app-link/source");
        checkedRoutes.ShouldContain("POST /api/app-link/source");
        checkedRoutes.ShouldContain("GET /api/app-link/source/preview");
        checkedRoutes.ShouldContain("POST /api/app-link/source/apply");
        checkedRoutes.ShouldContain("POST /api/app-link/source/refresh");
        checkedRoutes.ShouldContain("POST /api/app-link/source/confirm-host");
        checkedRoutes.ShouldContain("DELETE /api/app-link/source");
    }

    [Test]
    public async Task The_owner_session_gets_401_on_mcp()
    {
        _factory = new DictorApiFactory();
        using var owner = await _factory.CreateSignedInClientAsync();
        owner.DefaultRequestHeaders.Remove(HeaderNames.Origin);

        var cookieOnly = McpApi.RawPost(string.Empty, InitializeBody);
        cookieOnly.Headers.Remove("Authorization");
        var response = await owner.SendAsync(cookieOnly);
        var withForeignBearer = await owner.SendAsync(McpApi.RawPost("dictor_session_value", InitializeBody));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.WwwAuthenticate.ToString().ShouldBe(KcMcpAuthentication.BearerScheme);
        withForeignBearer.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static IEnumerable<string> Methods(RouteEndpoint endpoint) =>
        endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods is { Count: > 0 } methods ? methods : [AnyMethod];

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex RouteParameter();
}

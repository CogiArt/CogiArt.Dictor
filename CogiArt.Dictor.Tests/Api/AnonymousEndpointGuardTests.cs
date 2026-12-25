// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Mime;
using System.Text;
using System.Text.RegularExpressions;
using CogiArt.Dictor.Api.Presentation.Constants;
using CogiArt.Dictor.Tests.Integration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// Every endpoint needs the owner session unless it is on the short allow-list below. A new anonymous endpoint fails the first test;
/// an endpoint that answers anything but 401 without a session fails the second. The start of a proof at the house asks for the session
/// itself (<c>SignInLinkedApiTests</c>). The factory runs with a UI build, so the UI fallback
/// and the protected <c>api/{**path}</c> fallback are part of the sweep. A write carries an empty JSON body, so the MCP route reaches its
/// sign-in (the library's anonymous endpoint on <c>mcp</c> answers only other methods and non-JSON bodies, 405/415); the MCP route is
/// called like a tool, with the request header but without the page's <c>Origin</c>, which it refuses with 403.
/// </summary>
[TestFixture]
public partial class AnonymousEndpointGuardTests
{
    private const string AnyMethod = "*";
    private const string RouteValue = "00000000-0000-0000-0000-000000000001";
    private const string EmptyJsonObject = "{}";
    private const string McpPath = "/mcp";

    private static readonly string[] AnonymousAllowList =
    [
        "GET api/session",
        "POST api/session/setup",
        "POST api/session/setup/code",
        "POST api/session/setup/authenticator",
        "POST api/session/login",
        "POST api/session/logout",
        "POST api/app-link/sign-in/start",
        "POST api/app-link/sign-in/finish",
        "GET api/app-link/sign-in/source",
        "GET api/app-link/sign-in/apps",
        "POST api/app-link/sign-in/once",
        "POST api/app-link/sign-in/fresh/start",
        "GET api/instance/ping",
        "GET api/instance/busy",
        "GET {*path:nonfile}",
        "HEAD {*path:nonfile}",
        "* mcp",
        "GET health",
        "HEAD health",
    ];

    private string _uiRoot = null!;
    private DictorApiFactory _factory = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        await TestDatabase.ResetAsync();
        _uiRoot = Path.Combine(Path.GetTempPath(), $"dictor-guard-ui-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_uiRoot);
        await File.WriteAllTextAsync(Path.Combine(_uiRoot, UiHosting.IndexFile), "<html></html>");
        _factory = new DictorApiFactory(uiRootPath: _uiRoot);
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _factory.Dispose();
        Directory.Delete(_uiRoot, recursive: true);
    }

    [Test]
    public void Only_the_allow_listed_endpoints_are_anonymous()
    {
        var anonymous = Endpoints()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .SelectMany(Describe)
            .ToList();

        anonymous.ShouldBe(AnonymousAllowList, ignoreOrder: true);
    }

    [Test]
    public async Task Every_other_endpoint_answers_401_without_a_session_and_never_redirects()
    {
        using var client = _factory.CreateGuardedClient(allowAutoRedirect: false);
        using var tool = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        tool.DefaultRequestHeaders.Add(RequestGuardHeaders.RequiredHeaderName, RequestGuardHeaders.RequiredHeaderValue);
        var protectedEndpoints = Endpoints().Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null).ToList();
        protectedEndpoints.ShouldNotBeEmpty();

        foreach (var endpoint in protectedEndpoints)
        {
            foreach (var method in Methods(endpoint))
            {
                var httpMethod = method == AnyMethod ? HttpMethod.Get : new HttpMethod(method);
                var path = "/" + RouteParameter().Replace(endpoint.RoutePattern.RawText!.TrimStart('/'), RouteValue);

                var request = new HttpRequestMessage(httpMethod, path);
                if (httpMethod != HttpMethod.Get)
                {
                    request.Content = new StringContent(EmptyJsonObject, Encoding.UTF8, MediaTypeNames.Application.Json);
                }

                var response = await (path.StartsWith(McpPath, StringComparison.OrdinalIgnoreCase) ? tool : client).SendAsync(request);

                response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, $"{method} {path}");
                response.Headers.Location.ShouldBeNull($"{method} {path}");
            }
        }
    }

    private List<RouteEndpoint> Endpoints() =>
        _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToList();

    private static IEnumerable<string> Describe(RouteEndpoint endpoint) =>
        Methods(endpoint).Select(method => $"{method} {endpoint.RoutePattern.RawText!.TrimStart('/')}");

    private static IEnumerable<string> Methods(RouteEndpoint endpoint) =>
        endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods is { Count: > 0 } methods ? methods : [AnyMethod];

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex RouteParameter();
}

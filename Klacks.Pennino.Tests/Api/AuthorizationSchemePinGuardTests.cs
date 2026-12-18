// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Mcp.Auth;
using Klacks.Pennino.Api.Presentation.Security;
using Klacks.Pennino.Tests.Integration;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// Every authorization of an endpoint pins its scheme, so no endpoint depends on which scheme happens to be the default (an MCP token
/// must never count as the owner session): an authorization on an endpoint names a policy whose schemes are set, or names its schemes
/// itself, never the bare default policy alone; a policy object in the metadata has schemes too, and so has the fallback policy that
/// covers every endpoint without an authorization of its own. A bare authorization next to a policy object that pins exactly one known
/// scheme (the owner cookie or the library's MCP token, never both) is how ASP.NET Core writes <c>RequireAuthorization(policy)</c> (the
/// MCP area of Klacks.Common pins its routes so): the combined policy then signs in by that scheme only, because the default policy
/// names none. The scan is proven by bad samples.
/// </summary>
[TestFixture]
public class AuthorizationSchemePinGuardTests
{
    private PenninoApiFactory _factory = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        await TestDatabase.ResetAsync();
        _factory = new PenninoApiFactory();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown() => _factory.Dispose();

    [Test]
    public async Task No_endpoint_uses_an_authorization_without_a_pinned_scheme()
    {
        var policies = _factory.Services.GetRequiredService<IAuthorizationPolicyProvider>();
        var endpoints = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToList();
        var violations = new List<string>();

        foreach (var endpoint in endpoints)
        {
            var pinnedPolicy = endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>().Any(PinsOneKnownScheme);
            foreach (var data in endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>())
            {
                if (!(pinnedPolicy && IsBare(data)) && !await IsPinnedAsync(data, policies))
                {
                    violations.Add(endpoint.RoutePattern.RawText ?? endpoint.DisplayName ?? string.Empty);
                }
            }

            violations.AddRange(endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>()
                .Where(policy => policy.AuthenticationSchemes.Count == 0)
                .Select(_ => endpoint.RoutePattern.RawText ?? string.Empty));
        }

        endpoints.Count(endpoint => endpoint.Metadata.GetMetadata<IAuthorizeData>() is { Policy: OwnerSessionPolicy.Name }).ShouldBeGreaterThan(0);
        violations.ShouldBeEmpty();
        var authorization = _factory.Services.GetRequiredService<IOptions<AuthorizationOptions>>().Value;
        authorization.FallbackPolicy!.AuthenticationSchemes.ShouldNotBeEmpty();
        authorization.DefaultPolicy.AuthenticationSchemes.ShouldBeEmpty();
    }

    [Test]
    public async Task The_scan_detects_a_bare_authorization()
    {
        var policies = _factory.Services.GetRequiredService<IAuthorizationPolicyProvider>();

        (await IsPinnedAsync(new AuthorizeAttribute(), policies)).ShouldBeFalse();
        (await IsPinnedAsync(new AuthorizeAttribute(OwnerSessionPolicy.Name), policies)).ShouldBeTrue();
        (await IsPinnedAsync(new AuthorizeAttribute { AuthenticationSchemes = "Cookies" }, policies)).ShouldBeTrue();
        IsBare(new AuthorizeAttribute()).ShouldBeTrue();
        PinsOneKnownScheme(new AuthorizationPolicyBuilder(CookieAuthenticationDefaults.AuthenticationScheme).RequireAuthenticatedUser().Build()).ShouldBeTrue();
        PinsOneKnownScheme(new AuthorizationPolicyBuilder(KcMcpAuthentication.SchemeName).RequireAuthenticatedUser().Build()).ShouldBeTrue();
        PinsOneKnownScheme(new AuthorizationPolicyBuilder(CookieAuthenticationDefaults.AuthenticationScheme, KcMcpAuthentication.SchemeName)
            .RequireAuthenticatedUser().Build()).ShouldBeFalse();
        PinsOneKnownScheme(new AuthorizationPolicyBuilder("Other").RequireAuthenticatedUser().Build()).ShouldBeFalse();
        IsBare(new AuthorizeAttribute { Roles = "Admin" }).ShouldBeFalse();
    }

    private static bool PinsOneKnownScheme(AuthorizationPolicy policy) =>
        policy.AuthenticationSchemes is [var scheme]
        && (scheme == CookieAuthenticationDefaults.AuthenticationScheme || scheme == KcMcpAuthentication.SchemeName);

    private static bool IsBare(IAuthorizeData data) =>
        string.IsNullOrWhiteSpace(data.Policy) && string.IsNullOrWhiteSpace(data.Roles) && string.IsNullOrWhiteSpace(data.AuthenticationSchemes);

    private static async Task<bool> IsPinnedAsync(IAuthorizeData data, IAuthorizationPolicyProvider policies)
    {
        if (!string.IsNullOrWhiteSpace(data.AuthenticationSchemes))
        {
            return true;
        }

        return !string.IsNullOrWhiteSpace(data.Policy)
            && await policies.GetPolicyAsync(data.Policy) is { AuthenticationSchemes.Count: > 0 };
    }
}

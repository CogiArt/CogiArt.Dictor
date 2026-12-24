// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Hosting;
using CogiArt.Dictor.Api.Infrastructure.Persistence;
using CogiArt.Dictor.Api.Presentation.Constants;

namespace CogiArt.Dictor.Api.Presentation.Hosting;

/// <summary>
/// The anonymous health route <see cref="HealthEndpoint.Path"/> (GET and HEAD) for the Windows installer and Atrium: 200 with the body
/// <c>Healthy</c> when the database answers within <see cref="HealthEndpoint.DatabaseTimeoutSeconds"/> seconds (the answer is reused for
/// <see cref="DatabaseHealthCache.FreshForSeconds"/> seconds), otherwise 503 with <c>Unhealthy</c>; never cached, never more than that
/// word. On a server the answer is <c>Degraded</c> (still 200) while requests arrive with forwarded headers the proxy setting did not take.
/// It needs no session and no request header, and sits behind the host filtering, the canonical local address (<c>localhost</c> is
/// forwarded with 308, so a caller asks <c>127.0.0.1</c>) and the security headers like every route; a write to the path is not mapped.
/// </summary>
public static class HealthEndpointSetup
{
    private static readonly string[] Methods = [HttpMethods.Get, HttpMethods.Head];

    public static IServiceCollection AddDictorHealth(this IServiceCollection services, bool isServer)
    {
        services.AddSingleton<DatabaseHealthCache>();
        var checks = services.AddHealthChecks().AddCheck<DatabaseHealthCheck>(
            HealthEndpoint.DatabaseCheckName, timeout: TimeSpan.FromSeconds(HealthEndpoint.DatabaseTimeoutSeconds));
        if (isServer)
        {
            checks.AddCheck<KcForwardedHeadersHealthCheck>(HealthEndpoint.ProxyCheckName);
        }

        return services;
    }

    public static IEndpointConventionBuilder MapDictorHealth(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapHealthChecks(HealthEndpoint.Path)
            .WithMetadata(new HttpMethodMetadata(Methods))
            .AllowAnonymous();
}

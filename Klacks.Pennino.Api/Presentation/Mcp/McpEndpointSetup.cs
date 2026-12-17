// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Reflection;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Mcp;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Infrastructure.Repositories;
using Klacks.Pennino.Api.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.Protocol;

namespace Klacks.Pennino.Api.Presentation.Mcp;

/// <summary>
/// Wires the MCP server: the SDK in stateless mode with the server name, the assembly version and the fixed instructions, the two
/// handlers of <see cref="McpEndpointHandlers"/> (tools only; no resources, no prompts), the SDK's own log category switched off (it
/// would log tool names the caller sent), the log category of the token sign-in raised to Warning (its framework base logs every
/// failed sign-in and every challenge at Information, so bad tokens would grow the log), the token store, the client key source, the failure throttle, the writing jobs and their budget and limits, the call
/// limit per token; the token scheme <see cref="McpClaimTypes.Scheme"/> (added without changing the default scheme, so the owner's
/// cookie stays the fallback for every other route and a token opens nothing else) and the policy <see cref="McpPolicies.Token"/>, which
/// accepts only that scheme. <see cref="MapPenninoMcp"/> maps the SDK endpoint on <see cref="McpRoutes.Pattern"/>, marks it with
/// <see cref="PenninoMcpEndpointMetadata"/> and requires that policy and the rate limit. The request guard, <see cref="McpGateMiddleware"/>
/// and the rate limiter sit around the endpoint in <c>Program</c>.
/// </summary>
public static class McpEndpointSetup
{
    public static IServiceCollection AddPenninoMcpServer(this IServiceCollection services)
    {
        services.AddMcpServer(options =>
            {
                options.ServerInfo = new Implementation { Name = McpDefaults.ServerName, Version = ServerVersion() };
                options.ServerInstructions = McpServerTexts.Instructions;
            })
            .WithHttpTransport(transport => transport.SessionMode = HttpServerSessionMode.Stateless)
            .WithListToolsHandler((request, cancellationToken) => Handlers(request.Services).ListToolsAsync(request, cancellationToken))
            .WithCallToolHandler((request, cancellationToken) => Handlers(request.Services).CallToolAsync(request, cancellationToken));
        services.AddLogging(logging => logging
            .AddFilter(McpDefaults.SdkLogCategory, LogLevel.None)
            .AddFilter(typeof(PenninoMcpTokenAuthenticationHandler).FullName, LogLevel.Warning));
        services.AddScoped<IMcpTokenRepository, McpTokenRepository>();
        services.AddSingleton<IMcpUnauthorizedThrottle, McpUnauthorizedThrottle>();
        services.TryAddSingleton<IMcpBrakeKeySource, RemoteAddressBrakeKeySource>();
        services.TryAddSingleton(McpWritingLimits.Default);
        services.AddSingleton<McpWriteBudget>();
        services.AddSingleton<McpWritingJobs>();
        services.AddScoped<McpDraftGateway>();
        services.AddScoped<McpToolCallHandler>();
        services.AddScoped<McpEndpointHandlers>();
        services.AddPenninoMcpRateLimit();
        services.AddAuthentication()
            .AddScheme<PenninoMcpTokenSchemeOptions, PenninoMcpTokenAuthenticationHandler>(McpClaimTypes.Scheme, configureOptions: null);
        services.AddAuthorization(options => options.AddPolicy(
            McpPolicies.Token, new AuthorizationPolicyBuilder(McpClaimTypes.Scheme).RequireAuthenticatedUser().Build()));
        return services;
    }

    public static IEndpointConventionBuilder MapPenninoMcp(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapMcp(McpRoutes.Pattern)
            .WithMetadata(new PenninoMcpEndpointMetadata())
            .RequireAuthorization(McpPolicies.Token)
            .RequireRateLimiting(McpDefaults.RateLimitPolicy);

    private static string ServerVersion() =>
        typeof(McpEndpointSetup).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? string.Empty;

    private static McpEndpointHandlers Handlers(IServiceProvider? services) =>
        (services ?? throw new InvalidOperationException(McpServerTexts.InternalError)).GetRequiredService<McpEndpointHandlers>();
}

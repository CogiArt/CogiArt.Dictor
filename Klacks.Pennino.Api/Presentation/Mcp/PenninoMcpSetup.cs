// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Auth;
using Klacks.Common.Api.Mcp;
using Klacks.Common.Api.Mcp.Endpoints;
using Klacks.Common.Api.Mcp.Tools;
using Klacks.Pennino.Api.Application.Mcp;
using Klacks.Pennino.Api.Domain.Constants;
using Microsoft.Extensions.Logging.EventLog;

namespace Klacks.Pennino.Api.Presentation.Mcp;

/// <summary>
/// Pennino's use of the MCP area of Klacks.Common, which brings the tokens (create, list, revoke with the cancellation of the token's
/// running jobs), the sign-in on <c>/mcp</c> with its Origin rule and brakes, the call limits, the jobs and the token card. Pennino adds
/// the options (one owner, its token prefix and server name, the server instructions, the two scopes with "own orders" as default and
/// the job limits of <see cref="McpDefaults"/>, including 10 writing starts per token and hour and the job wait of 15 s, which
/// <see cref="JobWaitKey"/> can change; the library refuses the start unless it is greater than zero; above the clients' 30 s call deadline it defeats its purpose), its five tools and what they need, and maps the area with the owner's routes pinned to
/// the owner session scheme of the Auth area. The writing and reading tools reach the application only through <see cref="McpDraftGateway"/>. The
/// library silences the MCP SDK's log category, but the Windows event log keeps its own provider rule (Warning and up), which wins over
/// a rule for all providers; Pennino silences the category for that provider too, so no SDK line reaches the event log.
/// </summary>
public static class PenninoMcpSetup
{
    public const string JobWaitKey = "Mcp:Limits:" + nameof(KcMcpLimits.JobWaitMilliseconds);

    /// <param name="mcp">The MCP options of Klacks.Common, inside the AddKlacksCommon callback</param>
    /// <param name="configuration">The app configuration; only <see cref="JobWaitKey"/> is read from it</param>
    public static void Apply(KcMcpOptions mcp, IConfiguration configuration)
    {
        mcp.Enabled = true;
        mcp.SingleOwner = true;
        mcp.TokenPrefix = McpDefaults.TokenPrefix;
        mcp.ServerName = McpDefaults.ServerName;
        mcp.ServerInstructions = McpServerTexts.Instructions;
        mcp.Scopes = McpScopes.All;
        mcp.DefaultScope = McpScopes.OwnOrders;
        mcp.Limits.JobsPerOwner = McpDefaults.JobsPerOwner;
        mcp.Limits.JobsPerProcess = McpDefaults.JobsPerProcess;
        mcp.Limits.JobStartsPerTokenPerHour = McpDefaults.JobStartsPerTokenPerHour;
        mcp.Limits.JobWaitMilliseconds = configuration.GetValue(JobWaitKey, McpDefaults.JobWaitMilliseconds);
    }

    public static IServiceCollection AddPenninoMcpTools(this IServiceCollection services)
    {
        services.AddScoped<McpDraftGateway>();
        services.AddScoped<McpToolOrigins>();
        services.AddScoped<McpToolCallHandler>();
        services.AddLogging(logging => logging.AddFilter<EventLogLoggerProvider>(McpDefaults.SdkLogCategory, LogLevel.None));
        services.AddKlacksCommonMcpTool<CreateDraftTool>();
        services.AddKlacksCommonMcpTool<ReviseDraftTool>();
        services.AddKlacksCommonMcpTool<GetWritingResultTool>();
        services.AddKlacksCommonMcpTool<ListDraftsTool>();
        services.AddKlacksCommonMcpTool<GetDraftTool>();
        return services;
    }

    public static IEndpointRouteBuilder MapPenninoMcp(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapKlacksCommonMcp(KcAuthOptions.DefaultSchemeName);
}

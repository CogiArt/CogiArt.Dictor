// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Auth;
using CogiArt.Common.Api.Mcp;
using CogiArt.Common.Api.Mcp.Endpoints;
using CogiArt.Common.Api.Mcp.Tools;
using CogiArt.Dictor.Api.Application.Mcp;
using CogiArt.Dictor.Api.Domain.Constants;
using Microsoft.Extensions.Logging.EventLog;

namespace CogiArt.Dictor.Api.Presentation.Mcp;

/// <summary>
/// Dictor's use of the MCP area of CogiArt.Common, which brings the tokens (create, list, revoke with the cancellation of the token's
/// running jobs), the sign-in on <c>/mcp</c> with its Origin rule and brakes, the call limits, the jobs and the token card. Dictor adds
/// the options (one owner, its token prefix and server name, the server instructions, the two scopes with "own orders" as default and
/// the job limits of <see cref="McpDefaults"/>, including 10 writing starts per token and hour and the job wait of 15 s, which
/// <see cref="JobWaitKey"/> can change; the library refuses the start unless it is greater than zero; above the clients' 30 s call deadline it defeats its purpose), its five tools and what they need, and maps the area with the owner's routes pinned to
/// the owner session scheme of the Auth area. The one app a setup may issue a token for is Ratio, with the scope "own orders"; it is
/// declared also while the route is closed, because the setup asks what was issued before it opens the route. The writing and reading tools reach the application only through <see cref="McpDraftGateway"/>. The
/// library silences the MCP SDK's log category, but the Windows event log keeps its own provider rule (Warning and up), which wins over
/// a rule for all providers; Dictor silences the category for that provider too, so no SDK line reaches the event log.
/// </summary>
public static class DictorMcpSetup
{
    public const string JobWaitKey = "Mcp:Limits:" + nameof(KcMcpLimits.JobWaitMilliseconds);

    /// <summary>Opens <c>/mcp</c> in the server mode for programs of the same server; off, the route is closed there.</summary>
    public const string SameMachineKey = "Dictor:Mcp:AllowFromSameMachine";

    /// <param name="mcp">The MCP options of CogiArt.Common, inside the AddCogiArtCommon callback</param>
    /// <param name="configuration">The app configuration; only <see cref="JobWaitKey"/> and <see cref="SameMachineKey"/> are read from it</param>
    public static void Apply(KcMcpOptions mcp, IConfiguration configuration)
    {
        mcp.Enabled = true;
        mcp.SingleOwner = true;
        mcp.ServerAccess = configuration.GetValue(SameMachineKey, false) ? McpServerAccess.ThisMachine : McpServerAccess.Closed;
        mcp.TokenPrefix = McpDefaults.TokenPrefix;
        mcp.ServerName = McpDefaults.ServerName;
        mcp.ServerInstructions = McpServerTexts.Instructions;
        mcp.Scopes = McpScopes.All;
        mcp.DefaultScope = McpScopes.OwnOrders;
        mcp.AppPartners = [new KcMcpAppPartner(McpDefaults.RatioApp, McpDefaults.RatioLabel, McpScopes.OwnOrders)];
        mcp.Limits.JobsPerOwner = McpDefaults.JobsPerOwner;
        mcp.Limits.JobsPerProcess = McpDefaults.JobsPerProcess;
        mcp.Limits.JobStartsPerTokenPerHour = McpDefaults.JobStartsPerTokenPerHour;
        mcp.Limits.JobWaitMilliseconds = configuration.GetValue(JobWaitKey, McpDefaults.JobWaitMilliseconds);
    }

    public static IServiceCollection AddDictorMcpTools(this IServiceCollection services)
    {
        services.AddScoped<McpDraftGateway>();
        services.AddScoped<McpToolOrigins>();
        services.AddScoped<McpToolCallHandler>();
        services.AddLogging(logging => logging.AddFilter<EventLogLoggerProvider>(McpDefaults.SdkLogCategory, LogLevel.None));
        services.AddCogiArtCommonMcpTool<CreateDraftTool>();
        services.AddCogiArtCommonMcpTool<ReviseDraftTool>();
        services.AddCogiArtCommonMcpTool<GetWritingResultTool>();
        services.AddCogiArtCommonMcpTool<ListDraftsTool>();
        services.AddCogiArtCommonMcpTool<GetDraftTool>();
        return services;
    }

    public static IEndpointRouteBuilder MapDictorMcp(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapCogiArtCommonMcp(KcAuthOptions.DefaultSchemeName);
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json.Nodes;
using CogiArt.Common.Api.Mcp.Auth;
using CogiArt.Common.Api.Mcp.Jobs;
using CogiArt.Common.Api.Mcp.Tools;
using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Constants;

namespace CogiArt.Dictor.Api.Application.Mcp;

/// <summary>
/// Runs the calls of Dictor's five MCP tools for a token the library signed in. Arguments are read strictly (<see cref="McpArguments"/>).
/// The token's scope is turned into its order filter (<see cref="McpOrderVisibility"/>) for every path before anything else runs: list
/// and read get the filter, and a revision first reads the order with it, so an order the token may not see answers notFound like an
/// unknown one. Writing is narrower than reading: a revision is only allowed on an order this token created, whatever its scope; an
/// order it may read but did not create (started in Dictor or by another token) answers foreignOrder before any job starts (the
/// order handler checks it again). The writing tools start a job in the library's registry and wait its bounded time for it; an empty instruction and an
/// order the token may not see are refused before the start, so they cost no writing budget. The job answers busy (with the id of the
/// token's running job), writeLimit (the starts of the token's hour are used up) or working. Before a finished round is answered the
/// token is checked again: after a revocation the call answers tokenRevoked instead of the draft, also for a job the revocation
/// cancelled. get_writing_result finds only the token's own jobs. The library frames every success as untrusted content and caps the
/// text; a refusal is <c>{"code": ..., "reason": ...}</c>. Nothing is logged here.
/// A job runs in its own scope of the library, so it takes the gateway from that scope's services; the check before the save is
/// Dictor's own (<see cref="ToolOriginCheck"/> in the order handlers), not the library's job context.
/// </summary>
/// <param name="gateway">The only way into the application</param>
/// <param name="jobs">The library's job registry</param>
/// <param name="origins">Reads the token's origin marker</param>
/// <param name="check">Checks that the token is still active before a finished round is answered</param>
public sealed class McpToolCallHandler(
    McpDraftGateway gateway, McpJobRegistry jobs, McpToolOrigins origins, ToolOriginCheck check)
{
    /// <param name="call">The caller and the arguments it sent</param>
    public async Task<McpToolResult> CreateAsync(McpToolCall call, CancellationToken cancellationToken)
    {
        var args = new McpArguments(call.Arguments);
        if (!args.HasOnly(McpToolCatalog.InstructionArgument, McpToolCatalog.TemplateArgument, McpToolCatalog.VerbatimArgument)
            || !args.TryString(McpToolCatalog.InstructionArgument, true, OrderLimits.OwnerTextMaxLength, out var instruction)
            || !args.TryString(McpToolCatalog.TemplateArgument, false, OrderLimits.TemplateKeyMaxLength, out var template)
            || !args.TryBool(McpToolCatalog.VerbatimArgument, out var verbatim))
        {
            return McpJobAnswer.Refused(McpErrorCodes.InvalidInput);
        }

        if (string.IsNullOrWhiteSpace(instruction))
        {
            return McpJobAnswer.Refused(ErrorCodes.EmptyText);
        }

        return await StartAsync(
            call.Caller, (jobGateway, via, token) => jobGateway.CreateAsync(instruction!, verbatim, template, via, token), cancellationToken);
    }

    /// <param name="call">The caller and the arguments it sent</param>
    public async Task<McpToolResult> ReviseAsync(McpToolCall call, CancellationToken cancellationToken)
    {
        var args = new McpArguments(call.Arguments);
        if (!args.HasOnly(McpToolCatalog.OrderIdArgument, McpToolCatalog.InstructionArgument)
            || !args.TryGuid(McpToolCatalog.OrderIdArgument, true, out var orderId)
            || !args.TryString(McpToolCatalog.InstructionArgument, true, OrderLimits.OwnerTextMaxLength, out var instruction))
        {
            return McpJobAnswer.Refused(McpErrorCodes.InvalidInput);
        }

        if (string.IsNullOrWhiteSpace(instruction))
        {
            return McpJobAnswer.Refused(ErrorCodes.EmptyText);
        }

        var visibility = McpOrderVisibility.CreatedViaFilter(call.Caller);
        if (await gateway.GetOrderAsync(orderId!.Value, visibility, cancellationToken) is null)
        {
            return McpJobAnswer.Refused(ErrorCodes.NotFound);
        }

        if (visibility is null && await gateway.GetOrderAsync(orderId.Value, call.Caller.TokenId, cancellationToken) is null)
        {
            return McpJobAnswer.Refused(ErrorCodes.ForeignOrder, ErrorReasons.ForeignOrder);
        }

        return await StartAsync(
            call.Caller, (jobGateway, via, token) => jobGateway.ReviseAsync(orderId.Value, instruction!, via, token), cancellationToken);
    }

    /// <param name="call">The caller and the arguments it sent</param>
    public async Task<McpToolResult> ResultAsync(McpToolCall call, CancellationToken cancellationToken)
    {
        var args = new McpArguments(call.Arguments);
        if (!args.HasOnly(McpToolCatalog.JobIdArgument) || !args.TryGuid(McpToolCatalog.JobIdArgument, true, out var jobId))
        {
            return McpJobAnswer.Refused(McpErrorCodes.InvalidInput);
        }

        return jobs.Find(jobId!.Value, call.Caller.TokenId) is null
            ? McpJobAnswer.Refused(McpErrorCodes.UnknownJob)
            : await AnswerAsync(call.Caller, jobId.Value, cancellationToken);
    }

    /// <param name="call">The caller and the arguments it sent</param>
    public async Task<McpToolResult> ListAsync(McpToolCall call, CancellationToken cancellationToken)
    {
        var args = new McpArguments(call.Arguments);
        if (!args.HasOnly(McpToolCatalog.StateArgument, McpToolCatalog.LimitArgument)
            || !args.TryString(McpToolCatalog.StateArgument, false, McpToolCatalog.StateOpen.Length, out var state)
            || state is not (null or McpToolCatalog.StateOpen or McpToolCatalog.StateAll)
            || !args.TryInt(McpToolCatalog.LimitArgument, McpDefaults.DefaultListLimit, 1, McpDefaults.MaxListLimit, out var limit))
        {
            return McpJobAnswer.Refused(McpErrorCodes.InvalidInput);
        }

        var orders = (await gateway.ListAsync(
                McpOrderVisibility.CreatedViaFilter(call.Caller), state == McpToolCatalog.StateAll, limit, cancellationToken))
            .Select(order => (JsonNode?)McpViews.Summary(order))
            .ToArray();
        return McpToolResult.Ok(new JsonArray(orders));
    }

    /// <param name="call">The caller and the arguments it sent</param>
    public async Task<McpToolResult> GetAsync(McpToolCall call, CancellationToken cancellationToken)
    {
        var args = new McpArguments(call.Arguments);
        if (!args.HasOnly(McpToolCatalog.OrderIdArgument, McpToolCatalog.DraftIdArgument)
            || !args.TryGuid(McpToolCatalog.OrderIdArgument, true, out var orderId)
            || !args.TryGuid(McpToolCatalog.DraftIdArgument, false, out var draftId))
        {
            return McpJobAnswer.Refused(McpErrorCodes.InvalidInput);
        }

        var order = await gateway.GetOrderAsync(orderId!.Value, McpOrderVisibility.CreatedViaFilter(call.Caller), cancellationToken);
        if (order is null || (draftId is { } wanted && order.Drafts.All(candidate => candidate.Id != wanted)))
        {
            return McpJobAnswer.Refused(ErrorCodes.NotFound);
        }

        var shownId = draftId ?? order.Drafts.LastOrDefault()?.Id;
        var draft = shownId is { } id ? await gateway.GetDraftAsync(id, cancellationToken) : null;
        if (draft is not null && draft.OrderId != order.Id)
        {
            return McpJobAnswer.Refused(ErrorCodes.NotFound);
        }

        return McpToolResult.Ok(McpViews.Order(order, draft));
    }

    private async Task<McpToolResult> StartAsync(
        McpCaller caller,
        Func<McpDraftGateway, ToolOrigin, CancellationToken, Task<Outcome<OrderTurnResponse>>> work,
        CancellationToken cancellationToken)
    {
        if (await origins.ForAsync(caller, cancellationToken) is not { } via)
        {
            return McpJobAnswer.Refused(ErrorCodes.TokenRevoked);
        }

        var start = jobs.TryStart(
            caller,
            async (context, token) =>
                McpJobAnswer.Encode(await work(context.Services.GetRequiredService<McpDraftGateway>(), via, token)));
        switch (start.Outcome)
        {
            case McpJobStartOutcome.Started:
                return await AnswerAsync(caller, start.JobId!.Value, cancellationToken);
            case McpJobStartOutcome.TokenBusy:
                return McpJobAnswer.Refused(McpErrorCodes.Busy, runningJobId: start.JobId);
            case McpJobStartOutcome.StartLimitReached:
                return McpJobAnswer.Refused(McpErrorCodes.WriteLimit);
            default:
                return McpJobAnswer.Refused(McpErrorCodes.Busy);
        }
    }

    private async Task<McpToolResult> AnswerAsync(McpCaller caller, Guid jobId, CancellationToken cancellationToken)
    {
        var status = await jobs.WaitAsync(jobId, caller.TokenId, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        if (status is null)
        {
            return McpJobAnswer.Refused(McpErrorCodes.UnknownJob);
        }

        if (status.State == McpJobState.Running)
        {
            return McpToolResult.Ok(McpViews.Working(jobId));
        }

        if (!await check.IsActiveAsync(caller.TokenId, cancellationToken))
        {
            return McpJobAnswer.Refused(ErrorCodes.TokenRevoked);
        }

        return status.State == McpJobState.Succeeded ? McpJobAnswer.Decode(status.Result) : McpJobAnswer.Refused(McpErrorCodes.Failed);
    }
}

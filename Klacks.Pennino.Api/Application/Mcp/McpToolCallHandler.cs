// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// Runs one call of the five MCP tools for a signed-in token. Arguments are read strictly (<see cref="McpArguments"/>). The token's
/// visibility is checked here for every path before anything else runs: list and read get the filter, and a revision first reads the
/// order with it, so an order the token may not see answers notFound like an unknown one. The writing tools start a job
/// (<see cref="McpWritingJobs"/>) and wait a bounded time for it; an empty instruction is refused before the start, so it costs no
/// writing budget. Before a finished round is answered, the token is checked again: after a revocation the call answers tokenRevoked
/// instead of the draft. get_writing_result finds only the token's own jobs. Every success is
/// put into the untrusted frame and cut to the result limit; a refusal is <c>{"code": ..., "reason": ...}</c> (plus the running
/// <c>jobId</c> for busy). An unknown tool name answers null. Nothing is logged here.
/// </summary>
/// <param name="gateway">The only way into the application</param>
/// <param name="jobs">The writing jobs</param>
/// <param name="origins">Checks that the token is still active before a finished round is answered</param>
public sealed class McpToolCallHandler(McpDraftGateway gateway, McpWritingJobs jobs, ToolOriginCheck origins)
{
    private const string CodeKey = "code";
    private const string ReasonKey = "reason";
    private const string JobIdKey = "jobId";

    private static readonly JsonSerializerOptions Output = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <param name="caller">The signed-in token</param>
    /// <param name="name">The tool name the caller sent</param>
    /// <param name="arguments">The arguments the caller sent</param>
    /// <param name="cancellationToken">Ends the call (never a started job) when the caller gives up</param>
    public async Task<McpToolResult?> CallAsync(
        McpCaller caller, string? name, IDictionary<string, JsonElement>? arguments, CancellationToken cancellationToken)
    {
        var args = new McpArguments(arguments);
        return name switch
        {
            McpToolNames.CreateDraft => await CreateAsync(caller, args, cancellationToken),
            McpToolNames.ReviseDraft => await ReviseAsync(caller, args, cancellationToken),
            McpToolNames.GetWritingResult => await ResultAsync(caller, args, cancellationToken),
            McpToolNames.ListDrafts => await ListAsync(caller, args, cancellationToken),
            McpToolNames.GetDraft => await GetAsync(caller, args, cancellationToken),
            _ => null,
        };
    }

    private async Task<McpToolResult> CreateAsync(McpCaller caller, McpArguments args, CancellationToken cancellationToken)
    {
        if (!args.HasOnly(McpToolCatalog.InstructionArgument, McpToolCatalog.TemplateArgument, McpToolCatalog.VerbatimArgument)
            || !args.TryString(McpToolCatalog.InstructionArgument, true, OrderLimits.OwnerTextMaxLength, out var instruction)
            || !args.TryString(McpToolCatalog.TemplateArgument, false, OrderLimits.TemplateKeyMaxLength, out var template)
            || !args.TryBool(McpToolCatalog.VerbatimArgument, out var verbatim))
        {
            return Refused(McpErrorCodes.InvalidInput);
        }

        if (string.IsNullOrWhiteSpace(instruction))
        {
            return Refused(ErrorCodes.EmptyText);
        }

        return await StartAsync(
            caller, (jobGateway, token) => jobGateway.CreateAsync(instruction!, verbatim, template, caller.Origin, token), cancellationToken);
    }

    private async Task<McpToolResult> ReviseAsync(McpCaller caller, McpArguments args, CancellationToken cancellationToken)
    {
        if (!args.HasOnly(McpToolCatalog.OrderIdArgument, McpToolCatalog.InstructionArgument)
            || !args.TryGuid(McpToolCatalog.OrderIdArgument, true, out var orderId)
            || !args.TryString(McpToolCatalog.InstructionArgument, true, OrderLimits.OwnerTextMaxLength, out var instruction))
        {
            return Refused(McpErrorCodes.InvalidInput);
        }

        if (string.IsNullOrWhiteSpace(instruction))
        {
            return Refused(ErrorCodes.EmptyText);
        }

        if (await gateway.GetOrderAsync(orderId!.Value, caller.CreatedViaFilter, cancellationToken) is null)
        {
            return Refused(ErrorCodes.NotFound);
        }

        return await StartAsync(
            caller, (jobGateway, token) => jobGateway.ReviseAsync(orderId.Value, instruction!, caller.Origin, token), cancellationToken);
    }

    private async Task<McpToolResult> ResultAsync(McpCaller caller, McpArguments args, CancellationToken cancellationToken)
    {
        if (!args.HasOnly(McpToolCatalog.JobIdArgument) || !args.TryGuid(McpToolCatalog.JobIdArgument, true, out var jobId))
        {
            return Refused(McpErrorCodes.InvalidInput);
        }

        var job = jobs.Find(caller.TokenId, jobId!.Value);
        return job is null ? Refused(McpErrorCodes.UnknownJob) : await AnswerAsync(caller, job, cancellationToken);
    }

    private async Task<McpToolResult> ListAsync(McpCaller caller, McpArguments args, CancellationToken cancellationToken)
    {
        if (!args.HasOnly(McpToolCatalog.StateArgument, McpToolCatalog.LimitArgument)
            || !args.TryString(McpToolCatalog.StateArgument, false, McpToolCatalog.StateOpen.Length, out var state)
            || state is not (null or McpToolCatalog.StateOpen or McpToolCatalog.StateAll)
            || !args.TryInt(McpToolCatalog.LimitArgument, McpDefaults.DefaultListLimit, 1, McpDefaults.MaxListLimit, out var limit))
        {
            return Refused(McpErrorCodes.InvalidInput);
        }

        var orders = (await gateway.ListAsync(caller.CreatedViaFilter, state == McpToolCatalog.StateAll, limit, cancellationToken))
            .Select(order => (JsonNode?)McpViews.Summary(order))
            .ToArray();
        return Ok(new JsonArray(orders));
    }

    private async Task<McpToolResult> GetAsync(McpCaller caller, McpArguments args, CancellationToken cancellationToken)
    {
        if (!args.HasOnly(McpToolCatalog.OrderIdArgument, McpToolCatalog.DraftIdArgument)
            || !args.TryGuid(McpToolCatalog.OrderIdArgument, true, out var orderId)
            || !args.TryGuid(McpToolCatalog.DraftIdArgument, false, out var draftId))
        {
            return Refused(McpErrorCodes.InvalidInput);
        }

        var order = await gateway.GetOrderAsync(orderId!.Value, caller.CreatedViaFilter, cancellationToken);
        if (order is null || (draftId is { } wanted && order.Drafts.All(candidate => candidate.Id != wanted)))
        {
            return Refused(ErrorCodes.NotFound);
        }

        var shownId = draftId ?? order.Drafts.LastOrDefault()?.Id;
        var draft = shownId is { } id ? await gateway.GetDraftAsync(id, cancellationToken) : null;
        if (draft is not null && draft.OrderId != order.Id)
        {
            return Refused(ErrorCodes.NotFound);
        }

        return Ok(McpViews.Order(order, draft));
    }

    private async Task<McpToolResult> StartAsync(
        McpCaller caller, Func<McpDraftGateway, CancellationToken, Task<Outcome<OrderTurnResponse>>> work, CancellationToken cancellationToken)
    {
        var start = jobs.TryStart(caller.TokenId, work);
        if (start.Job is not { } job)
        {
            return Refused(start.ErrorCode!, runningJobId: start.RunningJobId);
        }

        return await AnswerAsync(caller, job, cancellationToken);
    }

    private async Task<McpToolResult> AnswerAsync(McpCaller caller, McpWritingJob job, CancellationToken cancellationToken)
    {
        if (!await jobs.WaitAsync(job, cancellationToken))
        {
            return Ok(McpViews.Working(job.Id));
        }

        var outcome = await job.Completion;
        if (!await origins.IsStillAllowedAsync(caller.Origin, cancellationToken))
        {
            return Refused(ErrorCodes.TokenRevoked);
        }

        return outcome.Succeeded ? Ok(McpViews.Done(outcome.Value!)) : Refused(outcome.ErrorCode!, outcome.Reason);
    }

    private static McpToolResult Ok(JsonNode data) => new(false, McpResultCap.Cut(McpUntrustedFrame.Wrap(data).ToJsonString(Output)));

    private static McpToolResult Refused(string code, string? reason = null, Guid? runningJobId = null)
    {
        var body = new JsonObject { [CodeKey] = code };
        if (reason is not null)
        {
            body[ReasonKey] = reason;
        }

        if (runningJobId is { } jobId)
        {
            body[JobIdKey] = jobId;
        }

        return new McpToolResult(true, body.ToJsonString(Output));
    }
}

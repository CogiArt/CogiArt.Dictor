// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json.Nodes;
using CogiArt.Common.Api.Mcp.Tools;
using CogiArt.Dictor.Api.Application.Resources;

namespace CogiArt.Dictor.Api.Application.Mcp;

/// <summary>
/// Carries the outcome of a writing round through the library's job registry, whose jobs end with JSON: a finished round as
/// <see cref="McpViews.Done"/>, a refused one as <c>{"code": ..., "reason": ...}</c>, each under an internal key that only this type
/// reads, so the tool answers a refusal of the round as a refusal (the registry calls both a success). Refusals also carry the running
/// job id for busy (<see cref="Refused"/>).
/// </summary>
public static class McpJobAnswer
{
    private const string DoneKey = "done";
    private const string RefusalKey = "refusal";
    private const string ReasonKey = "reason";
    private const string JobIdKey = "jobId";

    /// <param name="outcome">The outcome of the round</param>
    public static JsonObject Encode(Outcome<OrderTurnResponse> outcome) =>
        outcome.Succeeded
            ? new JsonObject { [DoneKey] = McpViews.Done(outcome.Value!) }
            : new JsonObject { [RefusalKey] = RefusalBody(outcome.ErrorCode!, outcome.Reason, null) };

    /// <summary>The tool answer of a finished job; a result this type did not write is the refusal <see cref="McpErrorCodes.Failed"/>.</summary>
    /// <param name="result">The result JSON of the job</param>
    public static McpToolResult Decode(JsonNode? result) => result switch
    {
        JsonObject done when done[DoneKey] is JsonObject turn => McpToolResult.Ok(turn.DeepClone()),
        JsonObject refused when refused[RefusalKey] is JsonObject body => new McpToolResult(true, body.DeepClone()),
        _ => Refused(McpErrorCodes.Failed),
    };

    /// <param name="code">The refusal code</param>
    /// <param name="reason">A fixed detail; null for none</param>
    /// <param name="runningJobId">The token's job that still runs, for busy; null for none</param>
    public static McpToolResult Refused(string code, string? reason = null, Guid? runningJobId = null) =>
        new(true, RefusalBody(code, reason, runningJobId));

    private static JsonObject RefusalBody(string code, string? reason, Guid? runningJobId)
    {
        var body = new JsonObject { [McpToolResult.CodeKey] = code };
        if (reason is not null)
        {
            body[ReasonKey] = reason;
        }

        if (runningJobId is { } jobId)
        {
            body[JobIdKey] = jobId;
        }

        return body;
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// The limits of the MCP writing calls: how long a call waits for its job before it answers working, how long a finished job is kept,
/// how many writing calls a token may make per window and how long the window is, and how many jobs may run per token and in the
/// process. Registered once; tests replace it to wait less.
/// </summary>
/// <param name="Wait">How long create_draft, revise_draft and get_writing_result wait for the job</param>
/// <param name="Retention">How long a finished job stays readable</param>
/// <param name="CallsPerWindow">Writing calls per token and window</param>
/// <param name="BudgetWindow">The window of the writing calls</param>
/// <param name="JobsPerToken">Jobs running at a time per token</param>
/// <param name="JobsPerProcess">Jobs running at a time in the process</param>
public sealed record McpWritingLimits(
    TimeSpan Wait, TimeSpan Retention, int CallsPerWindow, TimeSpan BudgetWindow, int JobsPerToken, int JobsPerProcess)
{
    public static McpWritingLimits Default { get; } = new(
        TimeSpan.FromSeconds(McpDefaults.JobWaitSeconds),
        TimeSpan.FromMinutes(McpDefaults.JobRetentionMinutes),
        McpDefaults.WritingCallsPerHour,
        TimeSpan.FromMinutes(McpDefaults.WriteBudgetWindowMinutes),
        McpDefaults.WritingJobsPerToken,
        McpDefaults.WritingJobsPerProcess);
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// The answer of a job start: the started job, or a refusal code (<see cref="McpErrorCodes.Busy"/> with the id of the token's running
/// job when it has one, or <see cref="McpErrorCodes.WriteLimit"/>).
/// </summary>
/// <param name="Job">The started job; null when refused</param>
/// <param name="ErrorCode">The refusal; null when started</param>
/// <param name="RunningJobId">The token's job that is still running, for busy</param>
public sealed record McpJobStart(McpWritingJob? Job, string? ErrorCode, Guid? RunningJobId);

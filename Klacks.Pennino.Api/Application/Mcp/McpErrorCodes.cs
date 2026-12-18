// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// The refusal codes only the MCP tools answer, next to Pennino's own <see cref="Constants.ErrorCodes"/>: a writing job of the token
/// (or the two jobs Pennino allows in all) is still running, the token's writing calls of the last hour are used up, a job id is
/// unknown to this token (or older than the retention, or lost by a restart), the arguments do not match the tool's schema, or a
/// writing job ended in an unexpected failure.
/// </summary>
public static class McpErrorCodes
{
    public const string Busy = "busy";
    public const string WriteLimit = "writeLimit";
    public const string UnknownJob = "unknownJob";
    public const string InvalidInput = "invalidInput";
    public const string Failed = "failed";
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// Pennino's own numbers and words of the MCP access for external AI tools; tokens, sign-in, brakes and jobs are the MCP area of
/// Klacks.Common. Here: the token prefix and the server name the clients see (both unchanged since 2026-12-17, so existing tokens and
/// client setups keep working), the log category of the MCP SDK, the jobs one owner and the process may run at a time (one per token as before, at most two together:
/// the library needs the per-owner limit below the per-process one, and Pennino has one owner), the writing starts one token may make
/// per hour (10, half the library default of 20: every start is a paid model call, lead decision 2026-12-18), how long a writing call
/// waits for its job (15 s instead of the library's 25 s, so the answer reaches a client with the usual 30 s call deadline, such as the
/// MCP client area of Klacks.Common, well in time; configurable), the wait hint of a working answer, and the output caps of the reading tools.
/// </summary>
public static class McpDefaults
{
    public const string TokenPrefix = "pennino_mcp_";
    public const string ServerName = "klacks-pennino";
    public const string SdkLogCategory = "ModelContextProtocol";

    public const int JobsPerOwner = 2;
    public const int JobsPerProcess = 3;
    public const int JobStartsPerTokenPerHour = 10;
    public const int JobWaitMilliseconds = 15_000;
    public const int RetryAfterSeconds = 10;

    public const int MaxBodyChars = 40_000;
    public const int MaxMessageChars = 2_000;
    public const int MaxMessages = 10;
    public const int DefaultListLimit = 20;
    public const int MaxListLimit = 50;
}

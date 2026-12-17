// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// The fixed numbers and words of the MCP access for external AI tools: how long a token lives, how many may be active, the shape of
/// the token string, the largest request body, the failed sign-ins one client address may make per window before it gets 429, how
/// often the last use is written, the call limit per token, the writing limits (calls per hour, jobs at a time, how long a call waits
/// for its job, how long a finished job is kept), the output caps, and the names of the endpoint, its rate-limit policy and the SDK
/// log category.
/// </summary>
public static class McpDefaults
{
    public const int TokenLifetimeDays = 90;
    public const int MaxActiveTokens = 10;
    public const int TokenRandomBytes = 32;
    public const string TokenPrefix = "pennino_mcp_";

    public const int MaxRequestBodyBytes = 64 * 1024;
    public const int UnauthorizedFailuresPerWindow = 20;
    public const int UnauthorizedWindowSeconds = 60;
    public const int MaxThrottledClients = 10_000;
    public const int ThrottlePruneIntervalSeconds = 1;
    public const string UnknownClientKey = "unknown";
    public const int LastUsedWriteIntervalSeconds = 60;

    public const int CallsPerMinute = 60;
    public const int RateLimitWindowSeconds = 60;
    public const string RateLimitPolicy = "PenninoMcpCalls";
    public const string UnidentifiedRateLimitKey = "unidentified";

    public const int WritingCallsPerHour = 20;
    public const int WriteBudgetWindowMinutes = 60;
    public const int WritingJobsPerToken = 1;
    public const int WritingJobsPerProcess = 2;
    public const int JobWaitSeconds = 25;
    public const int JobRetentionMinutes = 30;
    public const int MaxRetainedJobs = 256;
    public const int RetryAfterSeconds = 10;

    public const int MaxResultChars = 60_000;
    public const int MaxBodyChars = 40_000;
    public const int MaxMessageChars = 2_000;
    public const int MaxMessages = 10;
    public const int DefaultListLimit = 20;
    public const int MaxListLimit = 50;

    public const string SdkLogCategory = "ModelContextProtocol";
    public const string ServerName = "klacks-pennino";
    public const string TokenIdGuidFormat = "D";
}

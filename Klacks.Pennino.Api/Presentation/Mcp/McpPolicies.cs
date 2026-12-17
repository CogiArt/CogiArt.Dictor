// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Presentation.Mcp;

/// <summary>
/// The authorization policy of the MCP endpoint: only the scheme <see cref="McpClaimTypes.Scheme"/> and an authenticated principal.
/// The owner's session cookie does not count there.
/// </summary>
public static class McpPolicies
{
    public const string Token = "PenninoMcpTokenPolicy";
}

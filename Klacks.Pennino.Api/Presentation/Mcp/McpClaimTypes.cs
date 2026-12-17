// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Presentation.Mcp;

/// <summary>
/// The name of the MCP token sign-in scheme and the claims a signed-in MCP principal carries: the token id, its visibility (enum name),
/// and the label and last four characters for the origin marker. The principal carries no name of the owner.
/// </summary>
public static class McpClaimTypes
{
    public const string Scheme = "PenninoMcpToken";
    public const string TokenId = "pennino_mcp_token_id";
    public const string Visibility = "visibility";
    public const string Label = "label";
    public const string DisplaySuffix = "display_suffix";
}

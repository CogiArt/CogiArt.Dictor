// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// The MCP token a tool call signed in with: its id, which orders it may see and the origin marker its texts get.
/// </summary>
/// <param name="TokenId">The id of the token</param>
/// <param name="Visibility">Which orders the token may see</param>
/// <param name="Origin">The origin marker of the texts the token writes</param>
public sealed record McpCaller(Guid TokenId, McpVisibility Visibility, ToolOrigin Origin)
{
    /// <summary>The token id to filter orders by, or null when the token sees all orders.</summary>
    public Guid? CreatedViaFilter => Visibility == McpVisibility.AllOrders ? null : TokenId;
}

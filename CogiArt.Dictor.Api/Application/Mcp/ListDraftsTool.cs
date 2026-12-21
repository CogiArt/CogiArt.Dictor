// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Mcp.Tools;

namespace CogiArt.Dictor.Api.Application.Mcp;

/// <summary>
/// The MCP tool list_drafts: the orders the token may see, newest first; its descriptor is in <see cref="McpToolCatalog"/>, its work in <see cref="McpToolCallHandler"/>.
/// </summary>
/// <param name="handler">Runs the call</param>
public sealed class ListDraftsTool(McpToolCallHandler handler) : IKcMcpTool
{
    public McpToolDescriptor Descriptor => McpToolCatalog.ListDrafts;

    public Task<McpToolResult> CallAsync(McpToolCall call, CancellationToken cancellationToken) => handler.ListAsync(call, cancellationToken);
}

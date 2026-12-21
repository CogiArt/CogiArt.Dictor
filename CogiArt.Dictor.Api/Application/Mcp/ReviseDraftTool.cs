// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Mcp.Tools;

namespace CogiArt.Dictor.Api.Application.Mcp;

/// <summary>
/// The MCP tool revise_draft: the next instruction for an order the token may see; its descriptor is in <see cref="McpToolCatalog"/>, its work in <see cref="McpToolCallHandler"/>.
/// </summary>
/// <param name="handler">Runs the call</param>
public sealed class ReviseDraftTool(McpToolCallHandler handler) : IKcMcpTool
{
    public McpToolDescriptor Descriptor => McpToolCatalog.ReviseDraft;

    public Task<McpToolResult> CallAsync(McpToolCall call, CancellationToken cancellationToken) => handler.ReviseAsync(call, cancellationToken);
}

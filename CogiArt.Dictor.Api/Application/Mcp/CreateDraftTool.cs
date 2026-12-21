// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Mcp.Tools;

namespace CogiArt.Dictor.Api.Application.Mcp;

/// <summary>
/// The MCP tool create_draft: starts a new order and its first writing round; its descriptor is in <see cref="McpToolCatalog"/>, its work in <see cref="McpToolCallHandler"/>.
/// </summary>
/// <param name="handler">Runs the call</param>
public sealed class CreateDraftTool(McpToolCallHandler handler) : IKcMcpTool
{
    public McpToolDescriptor Descriptor => McpToolCatalog.CreateDraft;

    public Task<McpToolResult> CallAsync(McpToolCall call, CancellationToken cancellationToken) => handler.CreateAsync(call, cancellationToken);
}

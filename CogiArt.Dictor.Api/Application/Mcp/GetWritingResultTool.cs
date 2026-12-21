// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Mcp.Tools;

namespace CogiArt.Dictor.Api.Application.Mcp;

/// <summary>
/// The MCP tool get_writing_result: the result of a writing job of the same token; its descriptor is in <see cref="McpToolCatalog"/>, its work in <see cref="McpToolCallHandler"/>.
/// </summary>
/// <param name="handler">Runs the call</param>
public sealed class GetWritingResultTool(McpToolCallHandler handler) : IKcMcpTool
{
    public McpToolDescriptor Descriptor => McpToolCatalog.GetWritingResult;

    public Task<McpToolResult> CallAsync(McpToolCall call, CancellationToken cancellationToken) => handler.ResultAsync(call, cancellationToken);
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Mcp;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Klacks.Pennino.Api.Presentation.Mcp;

/// <summary>
/// The two request handlers of the MCP server (list tools, call a tool), registered with the SDK. Each reads the token from the
/// principal of the request (a request without one is refused) and hands the call to <see cref="McpToolCallHandler"/>. An unknown tool
/// name is the protocol error InvalidParams with <see cref="McpServerTexts.UnknownTool"/> (the name is never repeated); any other failure
/// is the protocol error -32603 with <see cref="McpServerTexts.InternalError"/> and is logged by its exception type only.
/// </summary>
/// <param name="calls">Runs a tool call</param>
/// <param name="logger">Receives the type of an unexpected exception</param>
public sealed class McpEndpointHandlers(McpToolCallHandler calls, ILogger<McpEndpointHandlers> logger)
{
    public ValueTask<ListToolsResult> ListToolsAsync(RequestContext<ListToolsRequestParams> request, CancellationToken cancellationToken)
    {
        CallerOf(request);
        return ValueTask.FromResult(new ListToolsResult { Tools = McpToolCatalog.All.Select(ToTool).ToList() });
    }

    public async ValueTask<CallToolResult> CallToolAsync(RequestContext<CallToolRequestParams> request, CancellationToken cancellationToken)
    {
        var caller = CallerOf(request);
        McpToolResult? result;
        try
        {
            result = await calls.CallAsync(caller, request.Params?.Name, request.Params?.Arguments, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning("An MCP tool call failed ({ExceptionType})", exception.GetType().Name);
            throw new McpProtocolException(McpServerTexts.InternalError, McpErrorCode.InternalError);
        }

        if (result is null)
        {
            throw new McpProtocolException(McpServerTexts.UnknownTool, McpErrorCode.InvalidParams);
        }

        return new CallToolResult { IsError = result.IsError, Content = [new TextContentBlock { Text = result.Text }] };
    }

    private static McpCaller CallerOf<TParams>(RequestContext<TParams> request) =>
        (request.User is { } user ? McpPrincipalReader.Read(user) : null)
        ?? throw new McpProtocolException(McpServerTexts.NotSignedIn, McpErrorCode.InvalidRequest);

    private static Tool ToTool(McpToolDescriptor descriptor) => new()
    {
        Name = descriptor.Name,
        Description = descriptor.Description,
        InputSchema = descriptor.InputSchema,
        Annotations = new ToolAnnotations
        {
            ReadOnlyHint = descriptor.ReadOnly,
            DestructiveHint = descriptor.Destructive,
            OpenWorldHint = descriptor.OpenWorld,
        },
    };
}

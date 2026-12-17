// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// One MCP tool as it is offered to a connected tool.
/// </summary>
/// <param name="Name">The tool name</param>
/// <param name="Description">What the tool does</param>
/// <param name="InputSchema">The JSON schema of its arguments</param>
/// <param name="ReadOnly">True when the tool changes nothing</param>
/// <param name="Destructive">True when the tool may replace or delete something that exists (a draft and its files)</param>
/// <param name="OpenWorld">True when the tool calls the configured model</param>
public sealed record McpToolDescriptor(
    string Name, string Description, JsonElement InputSchema, bool ReadOnly, bool Destructive, bool OpenWorld);

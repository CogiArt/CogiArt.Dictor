// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// The answer of one MCP tool call: JSON text, and whether it is a refusal (<c>{"code": ...}</c>).
/// </summary>
/// <param name="IsError">True for a refusal</param>
/// <param name="Text">The JSON text of the answer</param>
public sealed record McpToolResult(bool IsError, string Text);

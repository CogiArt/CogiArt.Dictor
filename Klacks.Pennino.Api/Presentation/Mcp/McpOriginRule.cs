// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Microsoft.Net.Http.Headers;

namespace Klacks.Pennino.Api.Presentation.Mcp;

/// <summary>
/// The browser-origin rule of the MCP endpoint: a request with an <c>Origin</c> header is refused, whatever its value. Browsers send
/// one on every POST, MCP clients such as Claude Code and mcp-remote send none, and Pennino has no browser client to allow, so this
/// closes cross-site requests and DNS rebinding from a web page.
/// </summary>
public static class McpOriginRule
{
    /// <param name="request">The incoming request</param>
    public static bool IsRefused(HttpRequest request) => request.Headers.ContainsKey(HeaderNames.Origin);
}

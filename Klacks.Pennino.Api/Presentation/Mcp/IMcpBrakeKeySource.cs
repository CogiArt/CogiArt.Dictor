// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Presentation.Mcp;

/// <summary>
/// Names the client of an MCP request for the failed sign-in brake. Pennino local uses the connection's remote address
/// (<see cref="RemoteAddressBrakeKeySource"/>); a server mode behind a proxy would register a source that reads the forwarded address
/// of a trusted proxy instead. The gate and the sign-in use the same source, so a key is counted and checked the same way.
/// </summary>
public interface IMcpBrakeKeySource
{
    /// <param name="context">The request</param>
    string KeyOf(HttpContext context);
}

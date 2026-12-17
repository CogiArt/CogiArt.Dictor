// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Presentation.Mcp;

/// <summary>
/// The client key of Pennino local: the connection's remote address, or <see cref="McpDefaults.UnknownClientKey"/> when there is none.
/// Pennino listens on loopback only, so every local tool has the same key.
/// </summary>
public sealed class RemoteAddressBrakeKeySource : IMcpBrakeKeySource
{
    public string KeyOf(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? McpDefaults.UnknownClientKey;
}

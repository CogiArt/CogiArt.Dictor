// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Presentation.Hosting;

/// <summary>
/// Request feature of a connection that had no IP address before the forwarded headers were applied: the unix socket of the proxy. Only
/// <see cref="ProxySocketMarker"/> sets it; no header can.
/// </summary>
public sealed class ProxySocketConnection
{
    public static readonly ProxySocketConnection Instance = new();

    private ProxySocketConnection()
    {
    }
}

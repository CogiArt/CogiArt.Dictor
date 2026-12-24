// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Presentation.Hosting;

/// <summary>
/// Marks a connection of the proxy's socket with <see cref="ProxySocketConnection"/>. It has to be registered before CogiArt.Common,
/// so that it runs before the library applies the forwarded headers: afterwards every connection has the client's address.
/// </summary>
public sealed class ProxySocketMarker : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, following) =>
        {
            if (context.Connection.RemoteIpAddress is null)
            {
                context.Features.Set(ProxySocketConnection.Instance);
            }

            return following(context);
        });
        next(app);
    };
}

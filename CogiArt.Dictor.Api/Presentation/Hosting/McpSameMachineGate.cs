// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;

namespace CogiArt.Dictor.Api.Presentation.Hosting;

/// <summary>
/// The app's lock of <c>/mcp</c> on a server (the proxy is the other one): 404 unless <c>Dictor:Mcp:AllowFromSameMachine</c> is on and
/// the request came over the proxy's socket with a loopback client address, that is from a program of the same server. Used in the
/// server mode only.
/// </summary>
/// <param name="next">The next step of the request pipeline</param>
/// <param name="configuration">The application configuration; only <see cref="AllowKey"/> is read</param>
public sealed class McpSameMachineGate(RequestDelegate next, IConfiguration configuration)
{
    public const string AllowKey = "Dictor:Mcp:AllowFromSameMachine";

    private const string Segment = "mcp";
    private const char Separator = '/';

    private readonly bool _allowed = configuration.GetValue(AllowKey, false);

    public Task InvokeAsync(HttpContext context)
    {
        if (!IsMcpPath(context.Request.Path) || (_allowed && IsFromThisServer(context)))
        {
            return next(context);
        }

        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return Task.CompletedTask;
    }

    private static bool IsFromThisServer(HttpContext context)
    {
        var client = context.Connection.RemoteIpAddress;
        return context.Features.Get<ProxySocketConnection>() is not null
            && client is not null
            && IPAddress.IsLoopback(client.IsIPv4MappedToIPv6 ? client.MapToIPv4() : client);
    }

    private static bool IsMcpPath(PathString path)
    {
        if (!path.HasValue)
        {
            return false;
        }

        var rest = path.Value.AsSpan().TrimStart(Separator);
        var end = rest.IndexOf(Separator);
        return (end < 0 ? rest : rest[..end]).Equals(Segment, StringComparison.OrdinalIgnoreCase);
    }
}

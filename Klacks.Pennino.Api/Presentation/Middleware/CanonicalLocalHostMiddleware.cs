// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Presentation.Hosting;
using Microsoft.AspNetCore.HostFiltering;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Klacks.Pennino.Api.Presentation.Middleware;

/// <summary>
/// Keeps Pennino under one browser origin: a request for the host name <c>localhost</c> (any case, any port) is answered with 308
/// (permanent, the method is kept) to the same path base, path and query on <see cref="CanonicalLocalAddress"/>, and goes no further.
/// The scheme, host and port of the target come from the listening address alone, never from the request, so the target always stays on
/// this computer; every character of the query outside printable ASCII is percent-encoded. The answer carries <c>no-store</c>. Without a
/// canonical address (a dynamic port, no loopback IP listener) every request passes unchanged. Runs after the host filtering, which
/// still refuses every other host name.
/// </summary>
/// <param name="next">The next step of the request pipeline</param>
/// <param name="configuration">The application configuration with the binding URLs</param>
/// <param name="hostFiltering">The host names the host filtering accepts</param>
public sealed class CanonicalLocalHostMiddleware(
    RequestDelegate next, IConfiguration configuration, IOptions<HostFilteringOptions> hostFiltering)
{
    private const string RootPath = "/";
    private const char FirstPrintableAscii = '!';
    private const char LastPrintableAscii = '~';

    private readonly string? _canonicalAddress =
        CanonicalLocalAddress.Of(configuration[LocalBindingCheck.UrlsKey], hostFiltering.Value.AllowedHosts);

    public Task InvokeAsync(HttpContext context)
    {
        if (_canonicalAddress is null || !CanonicalLocalAddress.IsForwardedHost(context.Request.Host.Host))
        {
            return next(context);
        }

        var request = context.Request;
        var path = request.PathBase.Add(request.Path).ToUriComponent();
        context.Response.StatusCode = StatusCodes.Status308PermanentRedirect;
        context.Response.Headers.CacheControl = CacheControlHeaderValue.NoStoreString;
        context.Response.Headers.Location =
            _canonicalAddress + (path.Length == 0 ? RootPath : path) + EscapeOutsidePrintableAscii(request.QueryString.ToUriComponent());
        return Task.CompletedTask;
    }

    private static string EscapeOutsidePrintableAscii(string value)
    {
        var escaped = new StringBuilder(value.Length);
        foreach (var rune in value.EnumerateRunes())
        {
            var text = rune.ToString();
            escaped.Append(rune.Value is >= FirstPrintableAscii and <= LastPrintableAscii ? text : Uri.EscapeDataString(text));
        }

        return escaped.ToString();
    }
}

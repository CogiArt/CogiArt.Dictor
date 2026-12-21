// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Presentation.Constants;
using CogiArt.Common.Api.Core;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace CogiArt.Dictor.Api.Presentation.Middleware;

/// <summary>
/// Keeps web pages in the user's browser from changing data through the local API: every request that is not GET, HEAD or OPTIONS
/// needs the custom header <c>X-Dictor-Request: 1</c> (a browser sends a preflight for it, and the API answers no CORS headers), and a
/// request the browser marks as cross-site is refused. Refused requests get 403 with an empty body. Only a GET or HEAD outside
/// <c>/api</c> (a UI page or file; <c>//api/x</c> counts as below <c>/api</c>) is not checked: the UI must load on a top-level
/// navigation from another site. Every write is checked on every path, with one exception: a POST to exactly <c>/mcp</c> (ordinal)
/// needs no header, because MCP clients send none (the route of the MCP area of CogiArt.Common, read from its options); the cross-site
/// rule still applies, and the library's MCP sign-in refuses every request with an <c>Origin</c> header, which a browser always sends on
/// a POST.
/// </summary>
/// <param name="next">The next step of the request pipeline</param>
/// <param name="options">The options of CogiArt.Common with the MCP route</param>
public sealed class RequestGuardMiddleware(RequestDelegate next, IOptions<CogiArtCommonOptions> options)
{
    public Task InvokeAsync(HttpContext context)
    {
        if (IsUiRead(context.Request))
        {
            return next(context);
        }

        if (IsCrossSite(context.Request))
        {
            return Refuse(context);
        }

        if (!IsReadOnly(context.Request) && !HasRequiredHeader(context.Request) && !IsMcpPost(context.Request, options.Value.Mcp.Route))
        {
            return Refuse(context);
        }

        return next(context);
    }

    private static Task Refuse(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }

    private static bool IsUiRead(HttpRequest request) =>
        (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
        && !ApiPaths.IsApiPath(request.Path);

    private static bool IsMcpPost(HttpRequest request, string mcpRoute) =>
        HttpMethods.IsPost(request.Method) && string.Equals(request.Path.Value, mcpRoute, StringComparison.Ordinal);

    private static bool IsReadOnly(HttpRequest request) =>
        HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method);

    private static bool HasRequiredHeader(HttpRequest request) =>
        request.Headers.TryGetValue(RequestGuardHeaders.RequiredHeaderName, out var values)
        && values.Count == 1
        && string.Equals(values[0], RequestGuardHeaders.RequiredHeaderValue, StringComparison.Ordinal);

    private static bool IsCrossSite(HttpRequest request) =>
        request.Headers.TryGetValue(RequestGuardHeaders.FetchSiteHeaderName, out StringValues values)
        && values.Any(value => string.Equals(value?.Trim(), RequestGuardHeaders.CrossSiteValue, StringComparison.OrdinalIgnoreCase));
}

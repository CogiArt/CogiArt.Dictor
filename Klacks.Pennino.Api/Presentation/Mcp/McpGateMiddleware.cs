// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Presentation.Hosting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Net.Http.Headers;

namespace Klacks.Pennino.Api.Presentation.Mcp;

/// <summary>
/// The gate in front of the MCP endpoint, placed after the request guard and before the UI files and the sign-in. It acts on a request
/// whose endpoint carries <see cref="PenninoMcpEndpointMetadata"/> or whose path is an MCP path (<see cref="McpRoutes.IsMcpPath"/>), and
/// answers with an empty body: any <c>Origin</c> header is 403 (<see cref="McpOriginRule"/>); any method but POST is 405 with <c>Allow:
/// POST</c> (so GET never reaches the UI fallback); a client whose window of failed sign-ins is full (<see
/// cref="IMcpUnauthorizedThrottle.IsBlocked"/>, keyed by <see cref="IMcpBrakeKeySource"/>) is 429 before the sign-in, so a flood of bad
/// tokens costs no hash and no database lookup (a valid token of that client waits for the window's end too); a body over <see
/// cref="McpDefaults.MaxRequestBodyBytes"/> is 413, by its length or, for a body without a length, by reading it into memory up to the
/// limit. A POST that routing sent to another endpoint (the 415 endpoint for a body that is not JSON, which sits behind the cookie
/// fallback) is answered here with the token scheme instead: 401 with the bearer challenge (counted by the failure throttle) without a
/// valid token, 415 with one; the session cookie plays no part. Every response of such a request carries <c>Cache-Control: no-store</c>.
/// There is no main switch: without an active token every call is 401.
/// </summary>
/// <param name="next">The next step of the request pipeline</param>
/// <param name="throttle">The counter of failed sign-ins</param>
/// <param name="brakeKeys">Names the client of the request</param>
public sealed class McpGateMiddleware(RequestDelegate next, IMcpUnauthorizedThrottle throttle, IMcpBrakeKeySource brakeKeys)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!IsMcpRequest(context))
        {
            await next(context);
            return;
        }

        context.Response.OnStarting(() =>
        {
            context.Response.Headers.CacheControl = McpRoutes.NoStore;
            return Task.CompletedTask;
        });

        if (McpOriginRule.IsRefused(context.Request))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        if (!HttpMethods.IsPost(context.Request.Method))
        {
            context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
            context.Response.Headers[HeaderNames.Allow] = HttpMethods.Post;
            return;
        }

        if (throttle.IsBlocked(brakeKeys.KeyOf(context)))
        {
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            return;
        }

        if (!await BodyFitsAsync(context.Request))
        {
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            return;
        }

        if (IsRoutedAwayFromTheEndpoint(context))
        {
            await AnswerWithoutTheEndpointAsync(context);
            return;
        }

        await next(context);
    }

    private static bool IsRoutedAwayFromTheEndpoint(HttpContext context) =>
        context.GetEndpoint() is { } endpoint && endpoint.Metadata.GetMetadata<PenninoMcpEndpointMetadata>() is null;

    private static async Task AnswerWithoutTheEndpointAsync(HttpContext context)
    {
        var result = await context.AuthenticateAsync(McpClaimTypes.Scheme);
        if (!result.Succeeded)
        {
            await context.ChallengeAsync(McpClaimTypes.Scheme);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status415UnsupportedMediaType;
    }

    private static bool IsMcpRequest(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<PenninoMcpEndpointMetadata>() is not null || McpRoutes.IsMcpPath(context.Request.Path);

    private static async Task<bool> BodyFitsAsync(HttpRequest request)
    {
        if (request.ContentLength is { } length)
        {
            return length <= McpDefaults.MaxRequestBodyBytes;
        }

        var body = await BoundedBodyReader.ReadAsync(request.Body, McpDefaults.MaxRequestBodyBytes, request.HttpContext.RequestAborted);
        if (body is null)
        {
            return false;
        }

        request.Body = new MemoryStream(body, writable: false);
        request.ContentLength = body.Length;
        return true;
    }
}

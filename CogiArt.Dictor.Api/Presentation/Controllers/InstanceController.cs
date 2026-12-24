// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Core;
using System.Net;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CogiArt.Dictor.Api.Presentation.Controllers;

/// <summary>
/// Tells the desktop shell whether a writing round runs: <c>GET api/instance/busy</c> (anonymous, loopback callers only, else 404;
/// a request that carries a proxy header <c>X-Forwarded-For</c>, <c>Forwarded</c> or <c>X-Real-IP</c> came through a proxy and counts
/// as not from this computer) answers <c>{"busy": true}</c> while one runs, so the shell asks once before it quits Dictor; it reveals
/// nothing else. The identity ping beside it comes from CogiArt.Common (<c>MapCogiArtCommonInstanceProof</c>).
/// </summary>
/// <param name="rounds">The writing rounds that run right now</param>
[ApiController]
[Route("api/instance")]
public sealed class InstanceController(RunningRounds rounds, IOptions<CogiArtCommonOptions> options) : ControllerBase
{
    private static readonly string[] ProxyHeaders = ["X-Forwarded-For", "Forwarded", "X-Real-IP"];

    [AllowAnonymous]
    [HttpGet("busy")]
    public IActionResult Busy() => FromThisComputer() ? Ok(new InstanceBusyResponse(rounds.Any)) : NotFound();

    // Never in the server mode: behind the reverse proxy a caller on the server itself would look local.
    private bool FromThisComputer() =>
        !options.Value.Hosting.IsServer &&
        HttpContext.Connection.RemoteIpAddress is { } remote && IPAddress.IsLoopback(remote) &&
        !ProxyHeaders.Any(Request.Headers.ContainsKey);
}

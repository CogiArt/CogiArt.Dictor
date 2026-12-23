// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Core;
using System.Net;
using CogiArt.Dictor.Api.Infrastructure.Security;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CogiArt.Dictor.Api.Presentation.Controllers;

/// <summary>
/// The identity ping of the desktop shell (anonymous, loopback callers only, else 404; a request that carries a proxy header
/// <c>X-Forwarded-For</c>, <c>Forwarded</c> or <c>X-Real-IP</c> came through a proxy and counts as not from this computer):
/// <c>GET api/instance/ping?nonce=</c> with exactly 64 hex digits answers <c>{"proof": "..."}</c>, the HMAC-SHA256 of the nonce
/// under this start's <see cref="InstanceSecret"/>. It reveals nothing but the proof; a malformed nonce is 400.
/// <c>GET api/instance/busy</c> (same rule) answers <c>{"busy": true}</c> while a writing round runs, so the shell asks
/// once before it quits Dictor; it reveals nothing else.
/// </summary>
/// <param name="secret">The secret of this start</param>
/// <param name="rounds">The writing rounds that run right now</param>
[ApiController]
[Route("api/instance")]
public sealed class InstanceController(InstanceSecret secret, RunningRounds rounds, IOptions<CogiArtCommonOptions> options) : ControllerBase
{
    private static readonly string[] ProxyHeaders = ["X-Forwarded-For", "Forwarded", "X-Real-IP"];

    [AllowAnonymous]
    [HttpGet("busy")]
    public IActionResult Busy() => FromThisComputer() ? Ok(new InstanceBusyResponse(rounds.Any)) : NotFound();

    [AllowAnonymous]
    [HttpGet("ping")]
    public IActionResult Ping([FromQuery] string? nonce)
    {
        if (!FromThisComputer())
        {
            return NotFound();
        }

        if (nonce is null || nonce.Length != InstanceSecret.NonceBytes * 2 || !nonce.All(char.IsAsciiHexDigit))
        {
            return BadRequest();
        }

        return Ok(new InstancePingResponse(secret.Prove(Convert.FromHexString(nonce))));
    }

    // Never in the server mode: behind the reverse proxy a caller on the server itself would look local.
    private bool FromThisComputer() =>
        !options.Value.Hosting.IsServer &&
        HttpContext.Connection.RemoteIpAddress is { } remote && IPAddress.IsLoopback(remote) &&
        !ProxyHeaders.Any(Request.Headers.ContainsKey);
}

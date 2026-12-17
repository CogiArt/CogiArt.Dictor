// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using Klacks.Pennino.Api.Infrastructure.Security;
using Klacks.Pennino.Api.Application.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Klacks.Pennino.Api.Presentation.Controllers;

/// <summary>
/// The identity ping of the desktop shell (anonymous, loopback callers only, else 404): <c>GET api/instance/ping?nonce=</c> with
/// exactly 64 hex digits answers <c>{"proof": "..."}</c>, the HMAC-SHA256 of the nonce under this start's <see cref="InstanceSecret"/>.
/// It reveals nothing but the proof; a malformed nonce is 400.
/// </summary>
/// <param name="secret">The secret of this start</param>
[ApiController]
[Route("api/instance")]
public sealed class InstanceController(InstanceSecret secret) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("ping")]
    public IActionResult Ping([FromQuery] string? nonce)
    {
        if (HttpContext.Connection.RemoteIpAddress is not { } remote || !IPAddress.IsLoopback(remote))
        {
            return NotFound();
        }

        if (nonce is null || nonce.Length != InstanceSecret.NonceBytes * 2 || !nonce.All(char.IsAsciiHexDigit))
        {
            return BadRequest();
        }

        return Ok(new InstancePingResponse(secret.Prove(Convert.FromHexString(nonce))));
    }
}

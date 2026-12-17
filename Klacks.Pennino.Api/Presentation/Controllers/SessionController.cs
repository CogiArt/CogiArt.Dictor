// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;
using Klacks.Pennino.Api.Presentation.Constants;
using Klacks.Pennino.Api.Presentation.Requests;
using Klacks.Pennino.Api.Presentation.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Klacks.Pennino.Api.Presentation.Controllers;

/// <summary>
/// The owner session: state (anonymous), first-start setup (anonymous, only while no owner exists, 409 afterwards), sign-in
/// (anonymous; 401 means "wrong password", 409 "set up first", 429 with <c>Retry-After</c> in seconds "the sign-in brake locks after
/// repeated wrong passwords, try again later") and sign-out of this browser (anonymous, always 204; with a valid session
/// it also revokes that session on the server). Setup and sign-in open a new server-side session and put only its random id into the
/// cookie. No answer carries a password or a session id. A body over <see cref="SessionRequestLimits.MaxBodyBytes"/> is refused with
/// 413 before it is read; a password outside the length rules is 400.
/// </summary>
/// <param name="mediator">Dispatches the commands and the query</param>
[ApiController]
[RequestSizeLimit(SessionRequestLimits.MaxBodyBytes)]
[Route("api/session")]
public sealed class SessionController(IMediator mediator) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public Task<SessionStateResponse> GetState(CancellationToken cancellationToken) =>
        mediator.Send(new GetSessionStateQuery(User.Identity?.IsAuthenticated == true), cancellationToken);

    [AllowAnonymous]
    [HttpPost("setup")]
    public async Task<IActionResult> Setup([FromBody] OwnerSetupInput input, CancellationToken cancellationToken)
    {
        var outcome = await mediator.Send(new SetupOwnerCommand(input.Password), cancellationToken);
        if (outcome.Result == SetupOwnerResult.AlreadyExists)
        {
            return Conflict();
        }

        if (outcome.SessionToken is not null)
        {
            await HttpContext.SignInOwnerAsync(outcome.SessionToken);
        }

        return NoContent();
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] OwnerLoginInput input, CancellationToken cancellationToken)
    {
        var outcome = await mediator.Send(new LoginOwnerCommand(input.Password, OwnerSessionFeature.Of(HttpContext)?.Id), cancellationToken);
        switch (outcome.Result)
        {
            case OwnerLoginResult.SignedIn:
                await HttpContext.SignInOwnerAsync(outcome.SessionToken!);
                return NoContent();
            case OwnerLoginResult.WrongPassword:
                return Unauthorized();
            case OwnerLoginResult.SetupRequired:
                return Conflict();
            case OwnerLoginResult.Braked:
                Response.Headers.RetryAfter = Math.Ceiling(outcome.RetryAfter!.Value.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                return StatusCode(StatusCodes.Status429TooManyRequests);
            default:
                throw new ArgumentOutOfRangeException(nameof(input), outcome.Result, null);
        }
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (OwnerSessionFeature.Of(HttpContext) is { } session)
        {
            await mediator.Send(new SignOutOwnerCommand(session.Id), cancellationToken);
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }
}

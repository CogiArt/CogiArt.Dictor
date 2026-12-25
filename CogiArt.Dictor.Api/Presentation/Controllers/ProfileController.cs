// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Hosting;
using CogiArt.Dictor.Api.Application.Commands;
using CogiArt.Dictor.Api.Application.Queries;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Infrastructure.Mediator;
using CogiArt.Dictor.Api.Presentation.Constants;
using CogiArt.Dictor.Api.Presentation.Errors;
using CogiArt.Dictor.Api.Presentation.Requests;
using CogiArt.Dictor.Api.Presentation.Security;
using Microsoft.AspNetCore.Mvc;

namespace CogiArt.Dictor.Api.Presentation.Controllers;

/// <summary>
/// The owner's own details, "Meine Angaben" (owner session required; writes need the request header): sender block, place,
/// country, signature and default language, used for every letter and offer.
/// </summary>
/// <param name="mediator">Dispatches the command and the query</param>
[ApiController]
[RequestSizeLimit(SessionRequestLimits.MaxBodyBytes)]
[Route("api/settings/profile")]
public sealed class ProfileController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [AllowRecoveryRestrictedSession]
    public Task<ProfileResponse> Get(CancellationToken cancellationToken) => mediator.Send(new GetProfileQuery(), cancellationToken);

    [HttpPut]
    [KcWrite(KcWriteKind.Ordinary)]
    public async Task<IActionResult> Save([FromBody] ProfileInput input, CancellationToken cancellationToken)
    {
        var outcome = await mediator.Send(new SaveProfileCommand(input.Sender, input.Place, input.Country, input.Signature, input.Language), cancellationToken);
        return outcome.Succeeded ? Ok(outcome.Value) : ErrorResults.From(outcome.ErrorCode!);
    }
}

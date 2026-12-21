// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Queries;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Infrastructure.Mediator;
using CogiArt.Dictor.Api.Presentation.Security;
using Microsoft.AspNetCore.Mvc;

namespace CogiArt.Dictor.Api.Presentation.Controllers;

/// <summary>
/// Lists the templates an order can use (owner session required).
/// </summary>
/// <param name="mediator">Dispatches the query</param>
[ApiController]
[Route("api/templates")]
public sealed class TemplatesController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [AllowRecoveryRestrictedSession]
    public Task<IReadOnlyList<TemplateResponse>> List(CancellationToken cancellationToken) =>
        mediator.Send(new GetTemplatesQuery(), cancellationToken);
}

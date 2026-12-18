// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;
using Klacks.Pennino.Api.Presentation.Security;
using Microsoft.AspNetCore.Mvc;

namespace Klacks.Pennino.Api.Presentation.Controllers;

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

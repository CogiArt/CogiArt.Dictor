// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;
using Klacks.Pennino.Api.Presentation.Constants;
using Klacks.Pennino.Api.Presentation.Security;
using Microsoft.AspNetCore.Mvc;

namespace Klacks.Pennino.Api.Presentation.Controllers;

/// <summary>
/// Released documents (owner session required): the list, and the download of exactly the released bytes as an attachment.
/// </summary>
/// <param name="mediator">Dispatches the queries</param>
[ApiController]
[Route("api/filings")]
public sealed class FilingsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [AllowRecoveryRestrictedSession]
    public Task<IReadOnlyList<FilingResponse>> List(CancellationToken cancellationToken) =>
        mediator.Send(new GetFilingsQuery(), cancellationToken);

    [HttpGet("{id:guid}/download")]
    [AllowRecoveryRestrictedSession]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken) =>
        await mediator.Send(new GetFilingDownloadQuery(id), cancellationToken) is { } download
            ? File(download.Bytes, DocumentMediaTypes.Of(download.Format), download.FileName)
            : NotFound();
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Queries;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Infrastructure.Mediator;
using CogiArt.Dictor.Api.Presentation.Constants;
using CogiArt.Dictor.Api.Presentation.Security;
using Microsoft.AspNetCore.Mvc;

namespace CogiArt.Dictor.Api.Presentation.Controllers;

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

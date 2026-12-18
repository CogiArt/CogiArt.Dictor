// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;
using Klacks.Pennino.Api.Presentation.Constants;
using Klacks.Pennino.Api.Presentation.Requests;
using Klacks.Pennino.Api.Presentation.Errors;
using Klacks.Pennino.Api.Presentation.Security;
using Microsoft.AspNetCore.Mvc;

namespace Klacks.Pennino.Api.Presentation.Controllers;

/// <summary>
/// Drafts (owner session required; writes need the request header): detail, PDF preview, release bound to the shown SHA-256,
/// filling in Distill placeholders bound to the same SHA-256 (no model involved), and discard. There is deliberately no route that hands out the Word bytes of a draft: they leave Pennino only as a filing, after the
/// release. A refused request answers <c>{"code": "..."}</c>.
/// </summary>
/// <param name="mediator">Dispatches the commands and queries</param>
[ApiController]
[RequestSizeLimit(SessionRequestLimits.MaxBodyBytes)]
[Route("api/drafts")]
public sealed class DraftsController(IMediator mediator) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [AllowRecoveryRestrictedSession]
    public async Task<ActionResult<DraftResponse>> Get(Guid id, CancellationToken cancellationToken) =>
        await mediator.Send(new GetDraftQuery(id), cancellationToken) is { } draft ? draft : NotFound();

    [HttpGet("{id:guid}/preview.pdf")]
    [AllowRecoveryRestrictedSession]
    public async Task<IActionResult> Preview(Guid id, CancellationToken cancellationToken) =>
        await mediator.Send(new GetDraftPreviewQuery(id), cancellationToken) is { } pdf
            ? File(pdf, DocumentMediaTypes.Pdf)
            : NotFound();

    [HttpPost("{id:guid}/release")]
    public async Task<IActionResult> Release(Guid id, [FromBody] ReleaseDraftInput input, CancellationToken cancellationToken)
    {
        var outcome = await mediator.Send(new ReleaseDraftCommand(id, input.Sha256 ?? string.Empty), cancellationToken);
        return outcome.Succeeded ? Ok(outcome.Value) : ErrorResults.From(outcome.ErrorCode!);
    }

    [HttpPost("{id:guid}/placeholders")]
    [AllowRecoveryRestrictedSession]
    public async Task<IActionResult> FillPlaceholders(Guid id, [FromBody] FillPlaceholdersInput input, CancellationToken cancellationToken)
    {
        var outcome = await mediator.Send(
            new FillPlaceholdersCommand(id, input.Sha256 ?? string.Empty, input.Values ?? []), cancellationToken);
        return outcome.Succeeded ? Ok(outcome.Value) : ErrorResults.From(outcome.ErrorCode!);
    }

    [HttpPost("{id:guid}/discard")]
    public async Task<IActionResult> Discard(Guid id, CancellationToken cancellationToken)
    {
        var outcome = await mediator.Send(new DiscardDraftCommand(id), cancellationToken);
        return outcome.Succeeded ? Ok(outcome.Value) : ErrorResults.From(outcome.ErrorCode!);
    }
}

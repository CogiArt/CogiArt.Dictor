// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Commands;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Handlers;

/// <summary>
/// The one way to release a draft: hands the draft and the shown hash to the release service.
/// </summary>
/// <param name="releases">Checks state and hash and files the stored bytes</param>
/// <param name="logger">Records releases and refusals (ids only)</param>
public sealed class ReleaseDraftCommandHandler(IDraftReleaseService releases, ILogger<ReleaseDraftCommandHandler> logger)
    : IRequestHandler<ReleaseDraftCommand, Outcome<FilingResponse>>
{
    public async Task<Outcome<FilingResponse>> Handle(ReleaseDraftCommand request, CancellationToken cancellationToken)
    {
        var outcome = await releases.ReleaseAsync(request.DraftId, request.Sha256, cancellationToken);
        if (outcome.Succeeded)
        {
            logger.LogInformation("Draft {DraftId} released as filing {FilingId}", request.DraftId, outcome.Value!.Id);
        }
        else
        {
            logger.LogWarning("Release of draft {DraftId} refused: {Code}", request.DraftId, outcome.ErrorCode);
        }

        return outcome;
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Discards a draft awaiting release (notFound for an unknown draft, notDiscardable in any other state). Its files stay on disk.
/// </summary>
/// <param name="drafts">Reads and discards the draft</param>
public sealed class DiscardDraftCommandHandler(IDraftRepository drafts) : IRequestHandler<DiscardDraftCommand, Outcome<DraftResponse>>
{
    public async Task<Outcome<DraftResponse>> Handle(DiscardDraftCommand request, CancellationToken cancellationToken)
    {
        var draft = await drafts.FindAsync(request.DraftId, cancellationToken);
        if (draft is null)
        {
            return Outcome<DraftResponse>.Fail(ErrorCodes.NotFound);
        }

        if (!await drafts.TryDiscardAsync(request.DraftId, cancellationToken))
        {
            return Outcome<DraftResponse>.Fail(ErrorCodes.NotDiscardable);
        }

        draft.State = DraftState.Discarded;
        var document = await drafts.FindFileAsync(draft.Id, DraftFiles.PrimaryKind(draft.Format), cancellationToken)
            ?? throw new InvalidOperationException("A draft has no primary file.");
        return Outcome<DraftResponse>.Ok(OrderResponses.ToDraft(draft, document, null));
    }
}

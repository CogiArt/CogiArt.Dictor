// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Queries;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Handlers;

/// <summary>
/// Reads one draft with the SHA-256 of its Word bytes and, after the release, its filing id.
/// </summary>
/// <param name="drafts">Reads the draft and its Word file</param>
/// <param name="filings">Finds the filing of a released draft</param>
public sealed class GetDraftQueryHandler(IDraftRepository drafts, IFilingReader filings) : IRequestHandler<GetDraftQuery, DraftResponse?>
{
    public async Task<DraftResponse?> Handle(GetDraftQuery request, CancellationToken cancellationToken)
    {
        var draft = await drafts.FindAsync(request.DraftId, cancellationToken);
        if (draft is null)
        {
            return null;
        }

        var document = await drafts.FindFileAsync(draft.Id, DraftFiles.PrimaryKind(draft.Format), cancellationToken)
            ?? throw new InvalidOperationException("A draft has no primary file.");
        var filingId = draft.State == DraftState.Released ? await filings.FindIdByDraftAsync(draft.Id, cancellationToken) : null;
        return OrderResponses.ToDraft(draft, document, filingId);
    }
}

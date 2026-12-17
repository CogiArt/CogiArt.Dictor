// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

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

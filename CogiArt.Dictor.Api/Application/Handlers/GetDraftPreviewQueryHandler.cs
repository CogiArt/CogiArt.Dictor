// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Queries;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Handlers;

/// <summary>
/// Reads the PDF preview of a draft. A discarded or superseded draft shows no preview any more (its files are deleted).
/// </summary>
/// <param name="drafts">Reads the draft and its preview file</param>
/// <param name="files">Reads the stored bytes</param>
public sealed class GetDraftPreviewQueryHandler(IDraftRepository drafts, IFileStore files) : IRequestHandler<GetDraftPreviewQuery, byte[]?>
{
    public async Task<byte[]?> Handle(GetDraftPreviewQuery request, CancellationToken cancellationToken)
    {
        var draft = await drafts.FindAsync(request.DraftId, cancellationToken);
        if (draft is null || draft.State is DraftState.Discarded or DraftState.Superseded)
        {
            return null;
        }

        var preview = await drafts.FindFileAsync(draft.Id, DraftFileKind.PdfPreview, cancellationToken);
        return preview is null ? null : await files.ReadAsync(preview.StorageKey, cancellationToken);
    }
}

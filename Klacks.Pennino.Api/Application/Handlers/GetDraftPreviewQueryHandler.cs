// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Reads the PDF preview of a draft. A discarded draft shows no preview any more.
/// </summary>
/// <param name="drafts">Reads the draft and its preview file</param>
/// <param name="files">Reads the stored bytes</param>
public sealed class GetDraftPreviewQueryHandler(IDraftRepository drafts, IFileStore files) : IRequestHandler<GetDraftPreviewQuery, byte[]?>
{
    public async Task<byte[]?> Handle(GetDraftPreviewQuery request, CancellationToken cancellationToken)
    {
        var draft = await drafts.FindAsync(request.DraftId, cancellationToken);
        if (draft is null || draft.State == DraftState.Discarded)
        {
            return null;
        }

        var preview = await drafts.FindFileAsync(draft.Id, DraftFileKind.PdfPreview, cancellationToken);
        return preview is null ? null : await files.ReadAsync(preview.StorageKey, cancellationToken);
    }
}

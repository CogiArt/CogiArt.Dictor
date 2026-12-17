// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Reads the stored bytes of a released document. Bytes that no longer have the released SHA-256 are never handed out.
/// </summary>
/// <param name="filings">Reads the filing</param>
/// <param name="files">Reads the stored bytes</param>
public sealed class GetFilingDownloadQueryHandler(IFilingReader filings, IFileStore files) : IRequestHandler<GetFilingDownloadQuery, FileDownload?>
{
    public async Task<FileDownload?> Handle(GetFilingDownloadQuery request, CancellationToken cancellationToken)
    {
        var view = await filings.FindAsync(request.FilingId, cancellationToken);
        if (view is null)
        {
            return null;
        }

        var bytes = await files.ReadAsync(view.Filing.StorageKey, cancellationToken);
        if (Sha256Hex.Of(bytes) != view.Filing.Sha256)
        {
            throw new InvalidOperationException("A filed letter no longer has its released SHA-256.");
        }

        var format = view.Filing.FileName.EndsWith(FileExtensions.Markdown, StringComparison.OrdinalIgnoreCase) ? DraftFormat.Markdown : DraftFormat.Docx;
        return new FileDownload(bytes, view.Filing.FileName, format);
    }
}

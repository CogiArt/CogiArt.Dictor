// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Queries;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Handlers;

/// <summary>
/// Reads the stored bytes of a released document; its format is the stored format of its draft, never guessed from the file name.
/// Bytes that no longer have the released SHA-256 are never handed out.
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

        return new FileDownload(bytes, view.Filing.FileName, view.Format);
    }
}

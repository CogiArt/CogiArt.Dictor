// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;

namespace Klacks.Pennino.Api.Application.Interfaces;

/// <summary>
/// Reads filings for the list and the download; it cannot create one.
/// </summary>
public interface IFilingReader
{
    Task<List<FilingView>> ListAsync(CancellationToken cancellationToken);

    Task<FilingView?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<Guid?> FindIdByDraftAsync(Guid draftId, CancellationToken cancellationToken);
}

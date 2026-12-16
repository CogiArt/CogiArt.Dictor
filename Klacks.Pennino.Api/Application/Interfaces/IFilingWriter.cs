// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Models.Orders;

namespace Klacks.Pennino.Api.Application.Interfaces;

/// <summary>
/// The filer: stores a copy of the stored Word bytes of a draft into a filing and marks draft and order released. Only the draft release
/// service may use it.
/// </summary>
public interface IFilingWriter
{
    /// <param name="draft">The draft to release</param>
    /// <param name="document">Its stored Word file</param>
    /// <param name="storedBytes">The bytes read back from the store for <paramref name="document"/>; the filing keeps a copy of exactly
    /// these bytes, and they must have the stored SHA-256</param>
    /// <param name="fileName">The file name of the later download</param>
    /// <param name="filedUtc">The moment of the release</param>
    /// <returns>The new filing id, or null when the draft no longer awaited release (nothing is stored then)</returns>
    Task<Guid?> FileAsync(
        Draft draft, DraftFile document, byte[] storedBytes, string fileName, DateTime filedUtc, CancellationToken cancellationToken);
}

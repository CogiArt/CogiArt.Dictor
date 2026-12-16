// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;

namespace Klacks.Pennino.Api.Application.Interfaces;

/// <summary>
/// Releases a draft bound to the SHA-256 the owner was shown. Only the release command handler may use it.
/// </summary>
public interface IDraftReleaseService
{
    /// <param name="draftId">The draft to release</param>
    /// <param name="sha256">The hex SHA-256 the owner saw, any case</param>
    /// <returns>The filing, or notFound, notReleasable or hashMismatch</returns>
    Task<Outcome<FilingResponse>> ReleaseAsync(Guid draftId, string sha256, CancellationToken cancellationToken);
}

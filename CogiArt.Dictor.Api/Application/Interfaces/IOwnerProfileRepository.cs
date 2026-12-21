// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Models;

namespace CogiArt.Dictor.Api.Application.Interfaces;

/// <summary>
/// Self-committing access to the one row of the owner's details.
/// </summary>
public interface IOwnerProfileRepository
{
    /// <returns>The stored details, or empty details in the default language when none are stored</returns>
    Task<OwnerProfile> GetAsync(CancellationToken cancellationToken);

    Task SaveAsync(OwnerProfile profile, CancellationToken cancellationToken);
}

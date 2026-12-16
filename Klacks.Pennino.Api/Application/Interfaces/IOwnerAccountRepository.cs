// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Models;

namespace Klacks.Pennino.Api.Application.Interfaces;

/// <summary>
/// Self-committing access to the single owner row.
/// </summary>
public interface IOwnerAccountRepository
{
    Task<OwnerAccount?> FindAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Inserts the owner row. Returns false, and writes nothing, when an owner exists already (also when another insert won a race).
    /// </summary>
    Task<bool> TryAddAsync(OwnerAccount owner, CancellationToken cancellationToken);

    /// <summary>
    /// Replaces only the hash (re-hash of the same password with current parameters), and only while the stored hash is still the
    /// one that was verified.
    /// </summary>
    /// <param name="verifiedPasswordHash">The stored hash the password was checked against</param>
    /// <param name="passwordHash">The new hash of the same password</param>
    /// <returns>False when no owner exists or the hash changed meanwhile; nothing is written then</returns>
    Task<bool> SavePasswordHashAsync(string verifiedPasswordHash, string passwordHash, CancellationToken cancellationToken);
}

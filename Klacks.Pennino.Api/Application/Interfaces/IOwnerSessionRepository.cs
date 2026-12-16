// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Models;

namespace Klacks.Pennino.Api.Application.Interfaces;

/// <summary>
/// Self-committing access to the server-side owner sessions. A session is found by the hash of the id in its cookie; ending a session
/// writes its revocation time.
/// </summary>
public interface IOwnerSessionRepository
{
    /// <summary>
    /// Adds the session in one transaction that locks the owner row: only while the stored password hash is still
    /// <paramref name="verifiedPasswordHash"/>, and when <paramref name="maxActive"/> sessions would be exceeded, the longest unused ones
    /// are revoked first. The session the sign-in replaces (the still valid cookie of the same browser) is revoked in the same
    /// transaction before the count.
    /// </summary>
    /// <param name="session">The new session; its creation time is the moment the active sessions are counted at</param>
    /// <param name="verifiedPasswordHash">The stored hash the password of this sign-in was checked against</param>
    /// <param name="maxActive">How many sessions may be active together, the new one included</param>
    /// <param name="replacedSessionId">The session of the cookie this sign-in came with; null when it came without a valid one</param>
    /// <returns>False when no owner exists or the password hash changed meanwhile; then nothing is written</returns>
    Task<bool> AddAsync(
        OwnerSession session, string verifiedPasswordHash, int maxActive, Guid? replacedSessionId, CancellationToken cancellationToken);

    /// <summary>The session with this hash that is active at <paramref name="nowUtc"/>, or null.</summary>
    /// <param name="tokenHash">Lower-case hex SHA-256 of the session id in the cookie</param>
    /// <param name="nowUtc">The moment the expiry is checked against</param>
    Task<OwnerSession?> FindActiveByHashAsync(string tokenHash, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Writes the last use and the new idle end of an unrevoked session, but only when it was last seen before
    /// <paramref name="seenBeforeUtc"/>, so a burst of requests writes the row at most once per interval.
    /// </summary>
    Task TouchAsync(Guid id, DateTime seenUtc, DateTime idleExpiresUtc, DateTime seenBeforeUtc, CancellationToken cancellationToken);

    /// <summary>Revokes one session that is active at <paramref name="revokedUtc"/>.</summary>
    /// <returns>False when no such active session exists</returns>
    Task<bool> RevokeAsync(Guid id, DateTime revokedUtc, CancellationToken cancellationToken);
}

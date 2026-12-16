// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Models;
using Klacks.Pennino.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Klacks.Pennino.Api.Infrastructure.Repositories;

/// <summary>
/// Stores the server-side owner sessions. A new session is added in one transaction that first locks the owner row
/// (<see cref="OwnerSessionCheckConstraints.OwnerRowLockSql"/>) and re-reads the password hash, so a sign-in checked against an old hash
/// adds nothing. The session of the cookie a sign-in came with is revoked first in the same transaction. Over the limit, the longest
/// unused sessions are revoked in the same transaction. A lookup by hash returns only a session active by
/// <see cref="OwnerSession.ActiveAt"/>. Revocations write the time once; rows are never deleted here.
/// </summary>
/// <param name="context">Database context of the current scope</param>
public sealed class OwnerSessionRepository(PenninoDbContext context) : IOwnerSessionRepository
{
    public async Task<bool> AddAsync(
        OwnerSession session, string verifiedPasswordHash, int maxActive, Guid? replacedSessionId, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var storedHashes = await context.Database
            .SqlQueryRaw<string>(OwnerSessionCheckConstraints.OwnerRowLockSql, session.OwnerId)
            .ToListAsync(cancellationToken);
        if (storedHashes.Count != 1 || !string.Equals(storedHashes[0], verifiedPasswordHash, StringComparison.Ordinal))
        {
            return false;
        }

        var now = session.CreatedUtc;
        if (replacedSessionId is { } replaced)
        {
            await context.OwnerSessions
                .Where(OwnerSession.ActiveAt(now))
                .Where(active => active.Id == replaced)
                .ExecuteUpdateAsync(setters => setters.SetProperty(active => active.RevokedUtc, now), cancellationToken);
        }

        var active = await context.OwnerSessions
            .Where(OwnerSession.ActiveAt(now))
            .OrderBy(row => row.LastSeenUtc)
            .ThenBy(row => row.CreatedUtc)
            .Select(row => row.Id)
            .ToListAsync(cancellationToken);
        var surplus = active.Count - (maxActive - 1);
        if (surplus > 0)
        {
            var evicted = active.Take(surplus).ToList();
            await context.OwnerSessions
                .Where(row => evicted.Contains(row.Id))
                .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.RevokedUtc, now), cancellationToken);
        }

        context.OwnerSessions.Add(session);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        context.Entry(session).State = EntityState.Detached;
        return true;
    }

    public Task<OwnerSession?> FindActiveByHashAsync(string tokenHash, DateTime nowUtc, CancellationToken cancellationToken) =>
        context.OwnerSessions.AsNoTracking()
            .Where(OwnerSession.ActiveAt(nowUtc))
            .FirstOrDefaultAsync(session => session.TokenHash == tokenHash, cancellationToken);

    public async Task TouchAsync(Guid id, DateTime seenUtc, DateTime idleExpiresUtc, DateTime seenBeforeUtc, CancellationToken cancellationToken) =>
        await context.OwnerSessions
            .Where(session => session.Id == id && session.RevokedUtc == null && session.LastSeenUtc < seenBeforeUtc)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(session => session.LastSeenUtc, seenUtc)
                    .SetProperty(session => session.IdleExpiresUtc, idleExpiresUtc),
                cancellationToken);

    public async Task<bool> RevokeAsync(Guid id, DateTime revokedUtc, CancellationToken cancellationToken) =>
        await context.OwnerSessions
            .Where(OwnerSession.ActiveAt(revokedUtc))
            .Where(session => session.Id == id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(session => session.RevokedUtc, revokedUtc), cancellationToken) == 1;
}

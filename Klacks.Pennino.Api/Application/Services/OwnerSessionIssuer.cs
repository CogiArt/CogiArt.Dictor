// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Models;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Opens a new server-side session after a successful sign-in: a new random id for every sign-in (no session fixation), the idle end
/// <see cref="OwnerSessionDefaults.IdleHours"/> hours and the absolute end <see cref="OwnerSessionDefaults.AbsoluteDays"/> days ahead. The
/// row is added only while the password hash the sign-in was checked against is still stored. A sign-in that came with a still valid
/// cookie ends that cookie's session in the same step. All times are UTC from <see cref="TimeProvider"/>.
/// </summary>
/// <param name="sessions">Stores the new session</param>
/// <param name="time">The time of the sign-in</param>
public sealed class OwnerSessionIssuer(IOwnerSessionRepository sessions, TimeProvider time)
{
    /// <param name="verifiedPasswordHash">The stored hash the password was checked against</param>
    /// <param name="replacedSessionId">The session of the cookie the sign-in came with; null without a valid cookie</param>
    /// <returns>The row id and the session id for the cookie, or null when no owner exists or the password changed meanwhile</returns>
    public async Task<OpenedOwnerSession?> OpenAsync(string verifiedPasswordHash, Guid? replacedSessionId, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var token = OwnerSessionTokens.New();
        var session = new OwnerSession
        {
            Id = Guid.NewGuid(),
            OwnerId = SingleRowIds.OwnerAccount,
            TokenHash = token.Hash,
            CreatedUtc = now,
            LastSeenUtc = now,
            AuthenticatedUtc = now,
            IdleExpiresUtc = now.AddHours(OwnerSessionDefaults.IdleHours),
            AbsoluteExpiresUtc = now.AddDays(OwnerSessionDefaults.AbsoluteDays),
        };

        return await sessions.AddAsync(session, verifiedPasswordHash, OwnerSessionDefaults.MaxActive, replacedSessionId, cancellationToken)
            ? new OpenedOwnerSession(session.Id, token.PlainToken)
            : null;
    }
}

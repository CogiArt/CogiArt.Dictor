// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Domain.Models;

/// <summary>
/// One signed-in browser of the owner, in <c>owner_session</c>. Only the lower-case hex SHA-256 of the random session id in the cookie is
/// stored (<see cref="TokenHash"/>), never the id itself. A session is active while it is not revoked, was used within the idle time and
/// is younger than the absolute limit: <see cref="IsActiveAt"/> and <see cref="ActiveAt"/> are the one rule for that (an end that equals
/// the moment counts as ended). The string form names the type only, so a log line that prints it never shows the hash.
/// </summary>
public class OwnerSession
{
    public Guid Id { get; set; }

    public int OwnerId { get; set; }

    [MaxLength(FieldLimits.SessionTokenHashLength)]
    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedUtc { get; set; }

    public DateTime LastSeenUtc { get; set; }

    public DateTime AuthenticatedUtc { get; set; }

    public DateTime IdleExpiresUtc { get; set; }

    public DateTime AbsoluteExpiresUtc { get; set; }

    public DateTime? RevokedUtc { get; set; }

    /// <param name="nowUtc">The moment the state is taken at</param>
    public bool IsActiveAt(DateTime nowUtc) => RevokedUtc is null && IdleExpiresUtc > nowUtc && AbsoluteExpiresUtc > nowUtc;

    /// <summary>The query form of <see cref="IsActiveAt"/>.</summary>
    /// <param name="nowUtc">The moment the state is taken at</param>
    public static Expression<Func<OwnerSession, bool>> ActiveAt(DateTime nowUtc) =>
        session => session.RevokedUtc == null && session.IdleExpiresUtc > nowUtc && session.AbsoluteExpiresUtc > nowUtc;

    public override string ToString() => nameof(OwnerSession);
}

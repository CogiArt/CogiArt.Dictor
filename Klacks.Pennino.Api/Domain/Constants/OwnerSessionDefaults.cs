// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// The fixed numbers of the server-side owner sessions: a session ends after <see cref="IdleHours"/> hours without a request and in any
/// case <see cref="AbsoluteDays"/> days after the sign-in; the last use is written at most once per <see cref="TouchIntervalSeconds"/>
/// seconds; at most <see cref="MaxActive"/> sessions are active (the longest unused one gives way); the cookie carries
/// <see cref="TokenRandomBytes"/> random bytes.
/// </summary>
public static class OwnerSessionDefaults
{
    public const int IdleHours = 48;
    public const int AbsoluteDays = 7;
    public const int TouchIntervalSeconds = 60;
    public const int MaxActive = 10;
    public const int TokenRandomBytes = 32;
}

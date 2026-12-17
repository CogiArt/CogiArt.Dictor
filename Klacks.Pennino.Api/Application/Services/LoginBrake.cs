// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// The sign-in brake of this process (in memory, one per API process; a restart clears it). It counts wrong passwords in a row; from
/// the fifth one on each locks the sign-in for 1 s, 2 s, 4 s … at most 60 s (<see cref="LoginBrakeDefaults"/>). While locked, a sign-in
/// is refused without checking the password, so parallel guesses gain nothing. A correct password clears the count.
/// </summary>
/// <param name="time">The clock</param>
public sealed class LoginBrake(TimeProvider time)
{
    private readonly Lock _gate = new();
    private int _failures;
    private DateTimeOffset _lockedUntil = DateTimeOffset.MinValue;

    /// <returns>The time until the lock ends, or null when a sign-in may be tried now</returns>
    public TimeSpan? RemainingLock()
    {
        lock (_gate)
        {
            var remaining = _lockedUntil - time.GetUtcNow();
            return remaining > TimeSpan.Zero ? remaining : null;
        }
    }

    /// <returns>The lock this failure started, or null while the failures are still free</returns>
    public TimeSpan? CountFailure()
    {
        lock (_gate)
        {
            _failures++;
            var braked = _failures - LoginBrakeDefaults.FreeFailures;
            if (braked <= 0)
            {
                return null;
            }

            var seconds = LoginBrakeDefaults.FirstDelaySeconds;
            for (var step = 1; step < braked && seconds < LoginBrakeDefaults.MaxDelaySeconds; step++)
            {
                seconds *= 2;
            }

            var delay = TimeSpan.FromSeconds(Math.Min(seconds, LoginBrakeDefaults.MaxDelaySeconds));
            _lockedUntil = time.GetUtcNow() + delay;
            return delay;
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _failures = 0;
            _lockedUntil = DateTimeOffset.MinValue;
        }
    }
}

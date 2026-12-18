// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Counts the writing rounds that run right now (from the UI, the bar or an MCP job), so the desktop shell can ask once before it
/// quits Pennino in the middle of one. A singleton; <see cref="OrderRoundService"/> calls <see cref="Begin"/> and <see cref="End"/>
/// around every round.
/// </summary>
public sealed class RunningRounds
{
    private int _count;

    /// <summary>True while at least one round runs.</summary>
    public bool Any => Volatile.Read(ref _count) > 0;

    public void Begin() => Interlocked.Increment(ref _count);

    public void End() => Interlocked.Decrement(ref _count);
}

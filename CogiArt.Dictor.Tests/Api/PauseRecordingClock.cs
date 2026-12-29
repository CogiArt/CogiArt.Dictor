// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Tests.Api;

/// <summary>A clock whose waits end at once until the wanted number of them is recorded; the last one never ends.</summary>
/// <param name="pauses">How many waits are recorded</param>
internal sealed class PauseRecordingClock(int pauses) : TimeProvider
{
    private readonly List<TimeSpan> _waits = [];
    private readonly TaskCompletionSource<IReadOnlyList<TimeSpan>> _recorded = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<IReadOnlyList<TimeSpan>> Recorded => _recorded.Task;

    public int Count => _waits.Count;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        _waits.Add(dueTime);
        var last = _waits.Count >= pauses;
        if (last)
        {
            _recorded.TrySetResult([.. _waits]);
        }

        return System.CreateTimer(callback, state, last ? Timeout.InfiniteTimeSpan : TimeSpan.Zero, period);
    }
}

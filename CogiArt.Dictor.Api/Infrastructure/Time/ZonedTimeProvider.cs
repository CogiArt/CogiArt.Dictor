// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Infrastructure.Time;

/// <summary>
/// A clock that takes the instant and the timers from another one but answers local time in a chosen zone.
/// </summary>
/// <param name="source">The clock that gives the instant</param>
/// <param name="zone">The zone of <see cref="TimeProvider.GetLocalNow"/></param>
public sealed class ZonedTimeProvider(TimeProvider source, TimeZoneInfo zone) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => zone;

    public override long TimestampFrequency => source.TimestampFrequency;

    public override DateTimeOffset GetUtcNow() => source.GetUtcNow();

    public override long GetTimestamp() => source.GetTimestamp();

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
        source.CreateTimer(callback, state, dueTime, period);
}

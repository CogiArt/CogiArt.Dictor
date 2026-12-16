// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Tests.Documents;

/// <summary>
/// A clock that always returns the same instant in a fixed local time zone.
/// </summary>
/// <param name="utcNow">The instant returned as now</param>
/// <param name="localOffset">The offset of the local time zone from UTC</param>
internal sealed class FixedTimeProvider(DateTimeOffset utcNow, TimeSpan localOffset) : TimeProvider
{
    private const string ZoneId = "Pennino-Test";

    public override DateTimeOffset GetUtcNow() => utcNow;

    public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone(ZoneId, localOffset, ZoneId, ZoneId);
}

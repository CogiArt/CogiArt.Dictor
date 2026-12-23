// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Infrastructure.Time;

/// <summary>
/// The clock of this installation. The date on a letter is "today" in the owner's time zone: <c>Dictor:TimeZone</c> (an IANA name such
/// as <c>Europe/Zurich</c>) when set, else the zone of the machine. A server usually runs on UTC, where the machine's zone would date a
/// letter written shortly after midnight with the day before. An unknown name stops the start.
/// </summary>
public static class DictorTimeZone
{
    public const string Key = "Dictor:TimeZone";
    public const string UnknownZoneProblem = "Dictor:TimeZone names no time zone of this system (use an IANA name such as Europe/Zurich).";

    /// <param name="configuration">The application configuration</param>
    /// <param name="clock">The source of the current instant; the system clock when null</param>
    public static TimeProvider Create(IConfiguration configuration, TimeProvider? clock = null)
    {
        var source = clock ?? TimeProvider.System;
        var name = configuration[Key]?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return source;
        }

        return TimeZoneInfo.TryFindSystemTimeZoneById(name, out var zone)
            ? new ZonedTimeProvider(source, zone)
            : throw new InvalidOperationException(UnknownZoneProblem);
    }
}

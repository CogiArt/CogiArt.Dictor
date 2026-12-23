// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Infrastructure.Time;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace CogiArt.Dictor.Tests.Application;

[TestFixture]
public class DictorTimeZoneTests
{
    private static readonly DateTimeOffset JustBeforeMidnightUtc = new(2026, 12, 31, 23, 30, 0, TimeSpan.Zero);

    [TestCase("Europe/Zurich", 2027, 1, 1)]
    [TestCase("UTC", 2026, 12, 31)]
    [TestCase("America/New_York", 2026, 12, 31)]
    public void Today_is_the_day_of_the_configured_zone(string zone, int year, int month, int day)
    {
        var time = DictorTimeZone.Create(Configuration(zone), new FixedClock(JustBeforeMidnightUtc));

        DateOnly.FromDateTime(time.GetLocalNow().DateTime).ShouldBe(new DateOnly(year, month, day));
        time.GetUtcNow().ShouldBe(JustBeforeMidnightUtc);
    }

    [TestCase(null)]
    [TestCase(" ")]
    public void Without_a_setting_the_zone_of_the_clock_stays(string? zone)
    {
        var clock = new FixedClock(JustBeforeMidnightUtc);

        DictorTimeZone.Create(Configuration(zone), clock).ShouldBeSameAs(clock);
    }

    [Test]
    public void An_unknown_zone_stops_the_start() =>
        Should.Throw<InvalidOperationException>(() => DictorTimeZone.Create(Configuration("Europe/Nowhere")))
            .Message.ShouldBe(DictorTimeZone.UnknownZoneProblem);

    private static IConfiguration Configuration(string? zone) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [DictorTimeZone.Key] = zone }).Build();

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

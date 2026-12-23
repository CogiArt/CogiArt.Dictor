// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Infrastructure.Documents;
using CogiArt.Dictor.Api.Infrastructure.Time;
using CogiArt.Dictor.Tests.Documents;
using DocumentFormat.OpenXml.Packaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

[TestFixture]
public class LetterDateZoneTests
{
    private const string DateCulture = "de-CH";
    private const string DateFormat = "d. MMMM yyyy";

    // UTC+14 and UTC-11: their dates always differ, so a letter dated with the zone of the machine cannot pass both.
    [TestCase("Pacific/Kiritimati")]
    [TestCase("Pacific/Pago_Pago")]
    public void The_app_dates_a_letter_in_the_configured_zone(string zone)
    {
        using var factory = new DictorApiFactory(settings: new Dictionary<string, string?> { [DictorTimeZone.Key] = zone });
        var renderer = factory.Services.GetServices<IDocumentRenderer>().OfType<WordLetterRenderer>().Single();

        var before = TodayIn(zone);
        var text = TextOf(renderer.Render(SampleLetters.FullParsed()));
        var after = TodayIn(zone);

        new[] { before, after }.ShouldContain(date => text.Contains(date));
    }

    // Switzerland changes the clock on 28 March and 31 October 2027 at 01:00 UTC: local midnight moves by an hour with it.
    [TestCase("2027-03-27T22:30:00Z", "27. März 2027")]
    [TestCase("2027-03-28T22:30:00Z", "29. März 2027")]
    [TestCase("2027-10-30T22:30:00Z", "31. Oktober 2027")]
    [TestCase("2027-10-31T22:30:00Z", "31. Oktober 2027")]
    public void The_day_of_a_letter_follows_the_change_of_the_clock(string utcNow, string expected)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [DictorTimeZone.Key] = "Europe/Zurich" })
            .Build();
        var time = DictorTimeZone.Create(configuration, new FixedClock(DateTimeOffset.Parse(utcNow, CultureInfo.InvariantCulture)));
        var renderer = new WordLetterRenderer(time, Options.Create(new LetterSettings()), new OpenXmlValidationGate());

        TextOf(renderer.Render(SampleLetters.FullParsed())).ShouldContain(expected);
    }

    private static string TodayIn(string zone) =>
        TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(zone))
            .ToString(DateFormat, CultureInfo.GetCultureInfo(DateCulture));

    private static string TextOf(byte[] letter)
    {
        using var document = WordprocessingDocument.Open(new MemoryStream(letter), false);
        return document.MainDocumentPart!.Document!.Body!.InnerText;
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.AboutMe;
using CogiArt.Dictor.Api.Application.Services;
using Shouldly;

namespace CogiArt.Dictor.Tests.AboutMe;

/// <summary>Which money a new offer is written in.</summary>
[TestFixture]
public class OfferCurrencyTests
{
    [TestCase("USD", false, null, "EUR", "USD")]
    [TestCase("USD", true, "CHF", null, "USD")]
    [TestCase(null, true, "CHF", "EUR", "CHF")]
    [TestCase(null, true, null, "EUR", "CHF")]
    [TestCase(null, false, null, "EUR", "EUR")]
    [TestCase(null, false, null, null, "CHF")]
    public void The_named_one_then_the_one_before_then_the_country_then_the_default(
        string? stated, bool hadOffer, string? before, string? ofCountry, string expected) =>
        OfferCurrency.Choose(stated, hadOffer, before, ofCountry).ShouldBe(expected);

    [TestCase("Schweiz", "CHF")]
    [TestCase("Deutschland", "EUR")]
    [TestCase("Vereinigtes Königreich", "GBP")]
    [TestCase("Musterland", null)]
    public async Task The_country_of_the_house_gives_the_currency(string country, string? expected) =>
        (await HouseIn(country, unreachable: false).CurrencyAsync(CancellationToken.None)).ShouldBe(expected);

    [Test]
    public async Task A_house_that_cannot_be_had_gives_none() =>
        (await HouseIn("Deutschland", unreachable: true).CurrencyAsync(CancellationToken.None)).ShouldBeNull();

    private static OwnerHouseDetails HouseIn(string country, bool unreachable) => new(new MarkerAboutMeReader
    {
        Now = new AboutMeDetails(new Dictionary<AboutMeKind, IReadOnlyList<string>> { [AboutMeKind.Country] = [country] }, unreachable),
    });
}

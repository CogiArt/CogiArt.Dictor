// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Constants;
using Shouldly;

namespace CogiArt.Dictor.Tests.Application;

/// <summary>
/// Guard for the document languages: a language cannot be half-added. Every entry has a well-formed unique code .NET knows, an
/// English name for the model and every printed label; every language with every offered country (and the countries the owner
/// named) gives a date and an amount without exception; de-CH stays byte-identical to the output before countries existed.
/// </summary>
[TestFixture]
public class DocumentLanguageCatalogGuardTests
{
    private static readonly DateOnly Sample = new(2026, 12, 17);
    private static readonly string[] NamedCountries = ["CH", "DE", "AT", "FR", "IT", "GB", "US"];

    private static IEnumerable<TestCaseData> Pairs() =>
        DocumentLanguageCatalog.Codes.SelectMany(language => NamedCountries.Concat(ProfileCountries.All).Distinct()
            .Select(country => new TestCaseData(language, country)));

    [Test]
    public void Every_language_has_a_unique_iso_code_an_english_name_and_every_label()
    {
        DocumentLanguageCatalog.Codes.Distinct().Count().ShouldBe(DocumentLanguageCatalog.Codes.Count);
        DocumentLanguageCatalog.Codes.ShouldContain(DocumentLanguages.Default);
        DocumentLanguageCatalog.Codes.ShouldContain(DocumentLanguages.Fallback);
        var labelProperties = typeof(OfferLabels).GetProperties();
        labelProperties.ShouldNotBeEmpty();

        foreach (var language in DocumentLanguageCatalog.All)
        {
            language.Code.Length.ShouldBe(2, language.Code);
            language.Code.All(char.IsAsciiLetterLower).ShouldBeTrue(language.Code);
            CultureInfo.GetCultureInfo(language.Code).TwoLetterISOLanguageName.ShouldBe(language.Code);
            DocumentLanguageCatalog.EnglishName(language.Code).ShouldNotBe(language.Code);
            foreach (var property in labelProperties)
            {
                ((string?)property.GetValue(language.Labels)).ShouldNotBeNullOrWhiteSpace($"{language.Code}.{property.Name}");
            }
        }
    }

    [TestCaseSource(nameof(Pairs))]
    public void Every_language_with_every_country_gives_a_date_and_an_amount(string language, string country)
    {
        var culture = DocumentCultures.For(language, country);

        culture.Language.Code.ShouldBe(language);
        culture.DatePattern.ShouldNotContain("ddd");
        culture.DatePattern.ShouldContain("MMMM");
        culture.ExcelDatePattern.ShouldMatch("^(?=.*d)(?=.*m)(?=.*yy)[dmy./\\- ]+$");
        DocumentCultures.Date(Sample, culture).ShouldContain("2026");
        DocumentCultures.Money(3600m, culture).ShouldContain("600");
    }

    [Test]
    public void German_for_switzerland_is_unchanged()
    {
        var culture = DocumentCultures.For("de", "CH");

        culture.CultureName.ShouldBe("de-CH");
        culture.DatePattern.ShouldBe("d. MMMM yyyy");
        culture.ExcelDatePattern.ShouldBe("dd.mm.yyyy");
        DocumentCultures.Date(Sample, culture).ShouldBe("17. Dezember 2026");
        DocumentCultures.Money(3600m, culture).ShouldBe("3'600.00");
    }

    [TestCase("fr", "CH", "17 décembre 2026", "3'600.00")]
    [TestCase("it", "CH", "17 dicembre 2026", "3'600.00")]
    [TestCase("en", "CH", "17 December 2026", "3'600.00")]
    [TestCase("en", "GB", "17 December 2026", "3,600.00")]
    [TestCase("en", "US", "December 17, 2026", "3,600.00")]
    [TestCase("de", "DE", "17. Dezember 2026", "3.600,00")]
    [TestCase("fr", "FR", "17 décembre 2026", "3 600,00")]
    [TestCase("it", "IT", "17 dicembre 2026", "3.600,00")]
    public void A_document_writes_dates_and_amounts_like_its_language_and_country(string language, string country, string date, string amount)
    {
        var culture = DocumentCultures.For(language, country);

        DocumentCultures.Date(Sample, culture).ShouldBe(date);
        DocumentCultures.Money(3600m, culture).ShouldBe(amount);
    }

    [Test]
    public void An_unknown_language_gives_german_and_an_empty_country_switzerland()
    {
        DocumentCultures.For("xx", null).CultureName.ShouldBe("de-CH");
    }
}

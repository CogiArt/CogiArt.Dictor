// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Constants;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Makes the culture of a document from its language and the country of the person's address: de + CH gives de-CH, fr + FR gives
/// fr-FR. Dates and separators come from .NET for that culture (a pair .NET does not know falls back to the neutral language
/// culture). The long date drops its weekday ("dddd, d. MMMM yyyy" becomes "d. MMMM yyyy"). One override: in the countries of
/// <see cref="SwissNumberCountries"/> every language writes amounts as 3'600.00 with an ASCII apostrophe (Swiss business usage;
/// .NET writes U+2019 or, for fr-CH, a narrow space and a comma).
/// </summary>
public static partial class DocumentCultures
{
    private const string MoneyPattern = "#,##0.00";
    private const string QuantityPattern = "#,##0.##";
    private const string CultureSeparator = "-";
    private const string SwissGroupSeparator = "'";
    private const string SwissDecimalSeparator = ".";
    private const string NegativeSign = "-";
    private const string TrimmedFromDate = " ,";

    private static readonly IReadOnlySet<string> SwissNumberCountries = new HashSet<string>(StringComparer.Ordinal) { ProfileCountries.Switzerland, ProfileCountries.Liechtenstein };

    /// <param name="language">The document language; an unknown one gives the default language</param>
    /// <param name="country">The country of the person's address; empty gives the default country</param>
    public static DocumentCulture For(string? language, string? country)
    {
        var documentLanguage = DocumentLanguageCatalog.For(language);
        var countryCode = string.IsNullOrWhiteSpace(country) ? ProfileCountries.Default : country.Trim().ToUpperInvariant();
        var culture = Resolve(documentLanguage.Code, countryCode);
        var dates = culture.DateTimeFormat;
        var swiss = SwissNumberCountries.Contains(countryCode);
        return new DocumentCulture(
            documentLanguage,
            culture.Name,
            Weekday().Replace(dates.LongDatePattern, string.Empty).Trim(TrimmedFromDate.ToCharArray()),
            dates.ShortDatePattern.ToLowerInvariant(),
            swiss ? SwissGroupSeparator : culture.NumberFormat.NumberGroupSeparator,
            swiss ? SwissDecimalSeparator : culture.NumberFormat.NumberDecimalSeparator);
    }

    /// <param name="date">A date</param>
    /// <param name="culture">The culture of the document</param>
    public static string Date(DateOnly date, DocumentCulture culture) =>
        date.ToString(culture.DatePattern, CultureInfo.GetCultureInfo(culture.CultureName));

    /// <param name="amount">A money amount</param>
    /// <param name="culture">The culture of the document</param>
    public static string Money(decimal amount, DocumentCulture culture) => amount.ToString(MoneyPattern, Numbers(culture));

    /// <param name="quantity">A quantity</param>
    /// <param name="culture">The culture of the document</param>
    public static string Quantity(decimal quantity, DocumentCulture culture) => quantity.ToString(QuantityPattern, Numbers(culture));

    private static CultureInfo Resolve(string language, string country)
    {
        try
        {
            return CultureInfo.GetCultureInfo(language + CultureSeparator + country);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.GetCultureInfo(language);
        }
    }

    private static NumberFormatInfo Numbers(DocumentCulture culture) =>
        new()
        {
            NumberGroupSeparator = culture.GroupSeparator,
            NumberDecimalSeparator = culture.DecimalSeparator,
            NegativeSign = NegativeSign,
        };

    [GeneratedRegex("d{4}[,\\s]*", RegexOptions.CultureInvariant)]
    private static partial Regex Weekday();
}

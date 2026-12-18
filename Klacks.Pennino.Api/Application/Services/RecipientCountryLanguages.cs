// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// The language of the recipient's country (ISO 3166-1 alpha-2 to ISO 639-1) where a country has one language of business
/// correspondence, and the countries with several (<see cref="IsMultilingual"/>), where the model decides from the recipient's
/// address. A listed language Pennino does not offer (Spanish, Chinese, ...) makes the document English with a note on the draft.
/// A country in neither list gives the default language.
/// </summary>
public static class RecipientCountryLanguages
{
    private static readonly IReadOnlyDictionary<string, string> Languages = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["AT"] = "de", ["DE"] = "de", ["LI"] = "de",
        ["AU"] = "en", ["GB"] = "en", ["IE"] = "en", ["NZ"] = "en", ["US"] = "en",
        ["FR"] = "fr", ["MC"] = "fr",
        ["IT"] = "it", ["SM"] = "it", ["VA"] = "it",
        ["AR"] = "es", ["CL"] = "es", ["CO"] = "es", ["ES"] = "es", ["MX"] = "es",
        ["BR"] = "pt", ["PT"] = "pt",
        ["CZ"] = "cs", ["DK"] = "da", ["GR"] = "el", ["HR"] = "hr", ["HU"] = "hu", ["JP"] = "ja", ["NL"] = "nl", ["NO"] = "no",
        ["PL"] = "pl", ["RO"] = "ro", ["SE"] = "sv", ["SI"] = "sl", ["SK"] = "sk", ["TR"] = "tr",
        ["IN"] = "en", ["SG"] = "en", ["ZA"] = "en",
        ["AE"] = "ar", ["EG"] = "ar", ["SA"] = "ar",
        ["CN"] = "zh", ["IL"] = "he", ["KR"] = "ko", ["RU"] = "ru", ["TW"] = "zh", ["UA"] = "uk",
    };

    private static readonly IReadOnlySet<string> Multilingual = new HashSet<string>(StringComparer.Ordinal) { "BE", "CA", "CH", "FI", "LU" };

    /// <param name="country">The recipient's country code</param>
    /// <returns>The one language of that country, null for a country with several languages or one not listed</returns>
    public static string? Of(string? country) => country is not null && Languages.TryGetValue(country, out var language) ? language : null;

    /// <param name="country">The recipient's country code</param>
    /// <returns>True for a country with several languages of business correspondence</returns>
    public static bool IsMultilingual(string? country) => country is not null && Multilingual.Contains(country);
}

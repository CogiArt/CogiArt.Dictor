// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Domain.Constants;

/// <summary>
/// The countries of the person's address (ISO 3166-1 alpha-2) the settings offer. The country and the document language together
/// give the date and number format of a document (fr + CH gives fr-CH). Switzerland is the default of a new and of an earlier profile.
/// </summary>
public static class ProfileCountries
{
    public const string Switzerland = "CH";
    public const string Liechtenstein = "LI";
    public const string Default = Switzerland;

    public static IReadOnlyList<string> All { get; } =
    [
        "AT", "AU", "BE", "CA", "CH", "CZ", "DE", "DK", "ES", "FI", "FR", "GB", "GR", "HU", "IE", "IT", "LI", "LU", "MC", "NL",
        "NO", "NZ", "PL", "PT", "SE", "SM", "US",
    ];

    /// <param name="country">A country code from a request</param>
    public static bool IsKnown(string? country) => All.Contains(country, StringComparer.Ordinal);
}

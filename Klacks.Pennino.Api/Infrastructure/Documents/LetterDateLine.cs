// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// Writes the place and date line of a letter, for example "Zürich, 16. Dezember 2026"; without a place only the date.
/// </summary>
internal static class LetterDateLine
{
    internal const string DateFormat = "d. MMMM yyyy";
    private const string PlaceSeparator = ", ";

    /// <param name="place">The place before the date; blank writes the date only</param>
    /// <param name="date">The local date of the letter</param>
    /// <param name="culture">The culture of the month name</param>
    /// <param name="format">The date format; <see cref="DateFormat"/> when omitted</param>
    internal static string Format(string place, DateOnly date, CultureInfo culture, string format = DateFormat)
    {
        var formattedDate = date.ToString(format, culture);
        return string.IsNullOrWhiteSpace(place) ? formattedDate : place.Trim() + PlaceSeparator + formattedDate;
    }
}

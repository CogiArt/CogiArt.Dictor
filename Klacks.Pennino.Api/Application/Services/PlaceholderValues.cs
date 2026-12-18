// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Text;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// The rules for a value the owner types in for a placeholder: one line of at most <see cref="PlaceholderFormat.ValueMaxLength"/>
/// characters without control characters, line or paragraph separators or the invisible and bidi characters <see cref="SafeText"/> removes, not blank and without a placeholder of its own (so a second
/// pass finds nothing new). For the body of a Word draft, which Pennino's Markdown dialect parses, the value is escaped: backslash,
/// asterisk, underscore and pipe always, and a leading hash, hyphen or the dot after leading digits, so a value never turns into
/// formatting, a table cell, a heading or a list item.
/// </summary>
public static class PlaceholderValues
{
    private const char Escape = '\\';
    private const string AlwaysEscaped = "\\*_|";
    private const string EscapedAtStart = "#-";
    private const char NumberEnd = '.';

    /// <param name="value">The typed value</param>
    public static bool IsAcceptable(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Length <= PlaceholderFormat.ValueMaxLength
        && !value.Any(IsLineBreakOrControl)
        && string.Equals(SafeText.Clean(value), value, StringComparison.Ordinal)
        && !DraftPlaceholders.Contains(value);

    /// <param name="value">An acceptable value</param>
    public static string ForWordBody(string value)
    {
        var escaped = new StringBuilder(value.Length);
        var leadingDigits = value.TakeWhile(char.IsAsciiDigit).Count();
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            var atStart = index == 0 && EscapedAtStart.Contains(character);
            var endsLeadingNumber = leadingDigits > 0 && index == leadingDigits && character == NumberEnd;
            if (AlwaysEscaped.Contains(character) || atStart || endsLeadingNumber)
            {
                escaped.Append(Escape);
            }

            escaped.Append(character);
        }

        return escaped.ToString();
    }

    private static bool IsLineBreakOrControl(char character) =>
        char.IsControl(character)
        || CharUnicodeInfo.GetUnicodeCategory(character) is UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
}

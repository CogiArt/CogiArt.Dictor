// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Text;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Makes text safe to store, to send and to log. <see cref="Clean"/> removes control characters other than tab and line feed
/// (PostgreSQL text refuses NUL, and PDF extraction can yield control characters for glyphs without a Unicode mapping) and invisible
/// format characters (bidi overrides, the tag block U+E0000–U+E007F, zero-width spaces: they can hide instructions from the owner)
/// but keeps the zero-width joiner and non-joiner that some scripts need; a lone surrogate becomes U+FFFD (it cannot be encoded as
/// UTF-8). <see cref="Cut"/> never splits a surrogate pair. <see cref="ForLog"/> also removes tab and line feed, so a value from a
/// document or a model cannot forge a log line.
/// </summary>
public static class SafeText
{
    private const int ZeroWidthNonJoiner = 0x200C;
    private const int ZeroWidthJoiner = 0x200D;

    /// <param name="text">Extracted text with LF line ends</param>
    public static string Clean(string text) => Filter(text, keepLayout: true);

    /// <param name="value">A value from a document, from the model or from the owner that goes into a log message</param>
    public static string ForLog(string value) => Filter(value, keepLayout: false);

    /// <param name="text">The text to cut</param>
    /// <param name="maxChars">The most characters to keep</param>
    public static string Cut(string text, int maxChars)
    {
        if (text.Length <= maxChars)
        {
            return text;
        }

        var length = Math.Max(maxChars, 0);
        if (length > 0 && char.IsHighSurrogate(text[length - 1]))
        {
            length--;
        }

        return text[..length];
    }

    private static string Filter(string text, bool keepLayout)
    {
        var clean = new StringBuilder(text.Length);
        foreach (var rune in text.EnumerateRunes())
        {
            if (!IsRemoved(rune, keepLayout))
            {
                clean.Append(rune.ToString());
            }
        }

        return clean.Length == text.Length && clean.Equals(text.AsSpan()) ? text : clean.ToString();
    }

    private static bool IsRemoved(Rune rune, bool keepLayout)
    {
        if (keepLayout && rune.Value is '\t' or '\n')
        {
            return false;
        }

        var category = Rune.GetUnicodeCategory(rune);
        return category == UnicodeCategory.Control
            || (category == UnicodeCategory.Format && rune.Value is not (ZeroWidthNonJoiner or ZeroWidthJoiner));
    }
}

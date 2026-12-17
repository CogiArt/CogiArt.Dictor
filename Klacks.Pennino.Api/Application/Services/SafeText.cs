// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Makes extracted text safe to store and to send: control characters other than tab and line feed are removed (PostgreSQL text
/// refuses NUL, and PDF extraction can yield control characters for glyphs without a Unicode mapping), and a cut never splits a
/// surrogate pair (a lone surrogate cannot be encoded as UTF-8).
/// </summary>
public static class SafeText
{
    /// <param name="text">Extracted text with LF line ends</param>
    public static string WithoutControlCharacters(string text)
    {
        if (!text.Any(IsRemoved))
        {
            return text;
        }

        var clean = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            if (!IsRemoved(character))
            {
                clean.Append(character);
            }
        }

        return clean.ToString();
    }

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

    private static bool IsRemoved(char character) => char.IsControl(character) && character is not ('\t' or '\n');
}

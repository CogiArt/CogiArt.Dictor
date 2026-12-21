// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.RegularExpressions;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Constants;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Finds and replaces Auditus placeholders (<see cref="PlaceholderFormat"/>) in the texts of a draft: its subject, its body and every
/// text of its fields (<see cref="DraftFieldTexts"/>). Replacing is one pass over each text, so a value is never searched again: the
/// result is exact and a second pass with the same values changes nothing. A placeholder without a value stays as it is.
/// </summary>
public static partial class DraftPlaceholders
{
    /// <param name="subject">The subject of the draft</param>
    /// <param name="fields">The fields of the draft</param>
    /// <param name="body">The body of the draft</param>
    /// <returns>The distinct placeholders in the order of their first appearance (subject, fields, body)</returns>
    public static IReadOnlyList<string> Find(string subject, DraftFields fields, string body)
    {
        var found = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        void Collect(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            foreach (Match match in Token().Matches(text))
            {
                var token = match.Groups[PlaceholderFormat.TokenGroup].Value;
                if (seen.Add(token))
                {
                    found.Add(token);
                }
            }
        }

        Collect(subject);
        DraftFieldTexts.Map(fields, text =>
        {
            Collect(text);
            return text;
        });
        Collect(body);
        return found;
    }

    /// <param name="text">Any text of the draft</param>
    public static bool Contains(string? text) => !string.IsNullOrEmpty(text) && Token().IsMatch(text);

    /// <param name="text">Any text of the draft</param>
    /// <param name="values">The value per placeholder, already made safe for the place it goes to</param>
    public static string Replace(string text, IReadOnlyDictionary<string, string> values) =>
        string.IsNullOrEmpty(text)
            ? text
            : Token().Replace(text, match => values.TryGetValue(match.Groups[PlaceholderFormat.TokenGroup].Value, out var value) ? value : match.Value);

    [GeneratedRegex(PlaceholderFormat.Pattern, RegexOptions.CultureInvariant)]
    private static partial Regex Token();
}

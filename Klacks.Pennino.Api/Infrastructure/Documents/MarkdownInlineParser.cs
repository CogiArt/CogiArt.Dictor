// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Documents;

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// Turns one line of text with <c>**bold**</c>, <c>*italic*</c> and <c>__underline__</c> into formatted runs. A marker only opens
/// before a non-blank character and only closes after one; a marker without its partner stays literal text. A backslash keeps the
/// next marker character literal. Adjacent runs with the same formatting are merged, empty runs dropped.
/// </summary>
internal static class MarkdownInlineParser
{
    private static readonly (string Marker, InlineStyle Style)[] Spans =
    [
        (MarkdownSyntax.BoldMarker, InlineStyle.Bold),
        (MarkdownSyntax.UnderlineMarker, InlineStyle.Underline),
        (MarkdownSyntax.ItalicMarker, InlineStyle.Italic),
    ];

    /// <param name="text">One line or joined lines of text with inline markup</param>
    internal static IReadOnlyList<InlineRun> Parse(string text)
    {
        var runs = new List<InlineRun>();
        ParseInto(text, InlineStyle.None, runs);
        return Merge(runs);
    }

    private static void ParseInto(string text, InlineStyle style, List<InlineRun> runs)
    {
        var literal = new StringBuilder();
        var index = 0;
        while (index < text.Length)
        {
            if (IsEscape(text, index))
            {
                literal.Append(text[index + 1]);
                index += 2;
                continue;
            }

            if (TryMatchSpan(text, index, out var marker, out var closeIndex, out var spanStyle))
            {
                runs.Add(new InlineRun(literal.ToString(), style));
                literal.Clear();
                var innerStart = index + marker.Length;
                ParseInto(text[innerStart..closeIndex], style | spanStyle, runs);
                index = closeIndex + marker.Length;
                continue;
            }

            literal.Append(text[index]);
            index++;
        }

        runs.Add(new InlineRun(literal.ToString(), style));
    }

    private static bool TryMatchSpan(string text, int index, out string marker, out int closeIndex, out InlineStyle style)
    {
        foreach (var span in Spans)
        {
            if (!text.AsSpan(index).StartsWith(span.Marker, StringComparison.Ordinal))
            {
                continue;
            }

            var innerStart = index + span.Marker.Length;
            if (innerStart >= text.Length
                || char.IsWhiteSpace(text[innerStart])
                || (span.Marker.Length == 1 && text[innerStart] == span.Marker[0]))
            {
                continue;
            }

            var close = span.Marker.Length == 1 ? FindSingleClose(text, innerStart) : FindDoubleClose(text, innerStart, span.Marker);
            if (close > innerStart)
            {
                marker = span.Marker;
                closeIndex = close;
                style = span.Style;
                return true;
            }
        }

        marker = string.Empty;
        closeIndex = -1;
        style = InlineStyle.None;
        return false;
    }

    private static int FindDoubleClose(string text, int innerStart, string marker)
    {
        var index = innerStart + 1;
        while (index <= text.Length - marker.Length)
        {
            if (IsEscape(text, index))
            {
                index += 2;
                continue;
            }

            var followedBySameCharacter = index + marker.Length < text.Length && text[index + marker.Length] == marker[0];
            if (text.AsSpan(index).StartsWith(marker, StringComparison.Ordinal)
                && !followedBySameCharacter
                && !char.IsWhiteSpace(text[index - 1]))
            {
                return index;
            }

            index++;
        }

        return -1;
    }

    private static int FindSingleClose(string text, int innerStart)
    {
        var marker = MarkdownSyntax.ItalicMarker[0];
        var index = innerStart + 1;
        while (index < text.Length)
        {
            if (IsEscape(text, index))
            {
                index += 2;
                continue;
            }

            if (text[index] != marker)
            {
                index++;
                continue;
            }

            var runLength = 1;
            while (index + runLength < text.Length && text[index + runLength] == marker)
            {
                runLength++;
            }

            if (runLength == MarkdownSyntax.BoldMarker.Length)
            {
                index += runLength;
                continue;
            }

            var candidate = index + runLength - 1;
            if (!char.IsWhiteSpace(text[index - 1]))
            {
                return candidate;
            }

            index += runLength;
        }

        return -1;
    }

    private static bool IsEscape(string text, int index) =>
        text[index] == MarkdownSyntax.EscapeMarker
        && index + 1 < text.Length
        && MarkdownSyntax.EscapableCharacters.Contains(text[index + 1]);

    private static List<InlineRun> Merge(List<InlineRun> runs)
    {
        var merged = new List<InlineRun>();
        foreach (var run in runs.Where(run => run.Text.Length > 0))
        {
            if (merged.Count > 0 && merged[^1].Style == run.Style)
            {
                merged[^1] = merged[^1] with { Text = merged[^1].Text + run.Text };
                continue;
            }

            merged.Add(run);
        }

        return merged;
    }
}

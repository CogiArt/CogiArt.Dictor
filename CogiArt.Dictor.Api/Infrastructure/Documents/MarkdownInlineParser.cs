// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Documents;

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// Turns one line of text with <c>**bold**</c>, <c>*italic*</c> and <c>__underline__</c> into formatted runs. A marker only opens
/// before a non-blank character and only closes after one; a marker without its partner stays literal text. A backslash keeps the
/// next marker character literal. Closers are looked up through <see cref="CloserSearch"/>, which remembers its
/// answers, so unmatched markers keep the parse linear. Adjacent runs with the same formatting are merged, empty runs dropped.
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
        var closers = new CloserSearch(text);
        var index = 0;
        while (index < text.Length)
        {
            if (IsEscape(text, index))
            {
                literal.Append(text[index + 1]);
                index += 2;
                continue;
            }

            if (TryMatchSpan(text, closers, index, out var marker, out var closeIndex, out var spanStyle))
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

    private static bool TryMatchSpan(string text, CloserSearch closers, int index, out string marker, out int closeIndex, out InlineStyle style)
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

            var close = closers.Find(span.Marker, innerStart + 1);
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

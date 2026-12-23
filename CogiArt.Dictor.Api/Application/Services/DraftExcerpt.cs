// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.RegularExpressions;
using CogiArt.Dictor.Api.Domain.Constants;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// The first words of a draft body as plain text for the list cards of the web app: Markdown marks, page breaks and table rules are
/// left out, lines are joined, and the result holds at most <see cref="OrderLimits.ExcerptMaxLength"/> characters. Never used for
/// MCP answers.
/// </summary>
public static partial class DraftExcerpt
{
    private const string Ellipsis = "…";
    private const char CellMark = '|';
    private const string PageBreakLine = "---pagebreak---";

    /// <param name="body">The Markdown body of a draft</param>
    /// <returns>The excerpt; null when the body holds no words</returns>
    public static string? From(string body)
    {
        var lines = body.Split('\n')
            .Select(line => line.Trim())
            .Where(line => line != PageBreakLine && !TableRule().IsMatch(line))
            .Select(line => Emphasis().Replace(BlockStart().Replace(line, string.Empty), string.Empty).Replace(CellMark, ' '));
        var text = Spaces().Replace(string.Join(' ', lines), " ").Trim();
        if (text.Length == 0)
        {
            return null;
        }

        return text.Length <= OrderLimits.ExcerptMaxLength
            ? text
            : SafeText.Cut(text, OrderLimits.ExcerptMaxLength - Ellipsis.Length).TrimEnd() + Ellipsis;
    }

    [GeneratedRegex(@"^\|?[\s:|-]+\|[\s:|-]*$")]
    private static partial Regex TableRule();

    [GeneratedRegex(@"^(#{1,6}|[-+]|\d+\.)\s+")]
    private static partial Regex BlockStart();

    [GeneratedRegex(@"\*\*|__|\*")]
    private static partial Regex Emphasis();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.RegularExpressions;
using CogiArt.Dictor.Api.Application.Constants;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// A short title from a text: its first non-empty line without leading heading marks, cut to <see cref="MaxLength"/> characters. The lines
/// Ratio puts around pasted text (<see cref="PastedTextMarks"/>) are no title; a line of the pasted text itself may be one.
/// </summary>
public static partial class OrderTitle
{
    public const int MaxLength = 80;

    private const char LineFeed = '\n';
    private const string HeadingMarks = "# ";

    /// <param name="text">An order text or a verbatim body</param>
    public static string From(string text)
    {
        var line = text.ReplaceLineEndings(LineFeed.ToString())
            .Split(LineFeed)
            .Select(candidate => candidate.Trim())
            .Where(candidate => candidate != PastedTextMarks.Notice && !PastedMark().IsMatch(candidate))
            .Select(candidate => candidate.TrimStart(HeadingMarks.ToCharArray()).Trim())
            .FirstOrDefault(candidate => candidate.Length > 0) ?? string.Empty;
        return line.Length <= MaxLength ? line : line[..MaxLength].TrimEnd();
    }

    [GeneratedRegex(PastedTextMarks.MarkPattern, RegexOptions.CultureInvariant)]
    private static partial Regex PastedMark();
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// A short title from a text: its first non-empty line without leading heading marks, cut to <see cref="MaxLength"/> characters.
/// </summary>
public static class OrderTitle
{
    public const int MaxLength = 80;

    private const char LineFeed = '\n';
    private const string HeadingMarks = "# ";

    /// <param name="text">An order text or a verbatim body</param>
    public static string From(string text)
    {
        var line = text.ReplaceLineEndings(LineFeed.ToString())
            .Split(LineFeed)
            .Select(candidate => candidate.Trim().TrimStart(HeadingMarks.ToCharArray()).Trim())
            .FirstOrDefault(candidate => candidate.Length > 0) ?? string.Empty;
        return line.Length <= MaxLength ? line : line[..MaxLength].TrimEnd();
    }
}

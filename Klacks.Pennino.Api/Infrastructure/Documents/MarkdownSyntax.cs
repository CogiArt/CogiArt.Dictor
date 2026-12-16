// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// The markers of Pennino's Markdown dialect: headings, lists, pipe tables, page breaks and the inline markers for bold, italic and
/// underline.
/// </summary>
internal static class MarkdownSyntax
{
    internal const char HeadingMarker = '#';
    internal const string BulletMarker = "- ";
    internal const char NumberedMarkerEnd = '.';
    internal const int MaxNumberDigits = 9;
    internal const string PageBreakLine = "---pagebreak---";
    internal const char TableCellSeparator = '|';
    internal const char TableAlignmentMarker = ':';
    internal const char TableRuleMarker = '-';
    internal const string BoldMarker = "**";
    internal const string UnderlineMarker = "__";
    internal const string ItalicMarker = "*";
    internal const char EscapeMarker = '\\';
    internal const string EscapableCharacters = "\\*_|#-.";
    internal const string LineJoiner = " ";
    internal const string LineBreak = "\n";
}

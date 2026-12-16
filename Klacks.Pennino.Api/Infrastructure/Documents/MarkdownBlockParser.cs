// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Documents;

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// Parses Pennino's Markdown dialect into document blocks: <c>#</c> to <c>###</c> headings, <c>- </c> and <c>1. </c> list items, GitHub
/// pipe tables (header, rule line, rows; missing cells are added empty, extra cells dropped), a line <c>---pagebreak---</c> and
/// paragraphs separated by blank lines. Lines of one paragraph are joined with a blank; a line right after a list item continues
/// that item. A numbered list keeps the number of its first item, and a numbered line never interrupts an open paragraph (a
/// wrapped "31. Dezember 2026" stays text). Anything the dialect does not know stays text, so no input is lost.
/// </summary>
public sealed class MarkdownBlockParser : IContentParser
{
    /// <param name="text">The typed or generated text; null or empty gives no blocks</param>
    public IReadOnlyList<DocumentBlock> Parse(string text)
    {
        var state = new ParseState();
        var lines = (text ?? string.Empty).ReplaceLineEndings(MarkdownSyntax.LineBreak).Split(MarkdownSyntax.LineBreak);
        var index = 0;
        while (index < lines.Length)
        {
            index = ParseLine(lines, index, state);
        }

        state.FlushAll();
        return state.Blocks;
    }

    private static int ParseLine(string[] lines, int index, ParseState state)
    {
        var line = lines[index].Trim();
        if (line.Length == 0)
        {
            state.FlushAll();
            return index + 1;
        }

        if (line == MarkdownSyntax.PageBreakLine)
        {
            state.FlushAll();
            state.Blocks.Add(new PageBreakBlock());
            return index + 1;
        }

        if (TryHeading(line, out var level, out var headingText))
        {
            state.FlushAll();
            state.Blocks.Add(new HeadingBlock(level, MarkdownInlineParser.Parse(headingText)));
            return index + 1;
        }

        if (TryListItem(line, out var kind, out var number, out var itemText)
            && !(kind == ListKind.Numbered && state.HasOpenParagraph))
        {
            state.AddListItem(kind, number, itemText);
            return index + 1;
        }

        if (MarkdownTableRows.IsRow(line) && index + 1 < lines.Length && MarkdownTableRows.IsSeparator(lines[index + 1].Trim()))
        {
            state.FlushAll();
            return ParseTable(lines, index, state);
        }

        state.AddText(line);
        return index + 1;
    }

    private static int ParseTable(string[] lines, int headerIndex, ParseState state)
    {
        var header = MarkdownTableRows.SplitCells(lines[headerIndex].Trim());
        var rows = new List<TableRow>();
        var index = headerIndex + 2;
        while (index < lines.Length && MarkdownTableRows.IsRow(lines[index].Trim()))
        {
            rows.Add(ToRow(MarkdownTableRows.SplitCells(lines[index].Trim()), header.Count));
            index++;
        }

        state.Blocks.Add(new TableBlock(ToRow(header, header.Count), rows));
        return index;
    }

    private static TableRow ToRow(IReadOnlyList<string> cells, int columnCount) =>
        new(Enumerable.Range(0, columnCount)
            .Select(column => column < cells.Count ? MarkdownInlineParser.Parse(cells[column]) : (IReadOnlyList<InlineRun>)[])
            .ToList());

    private static bool TryHeading(string line, out int level, out string text)
    {
        level = 0;
        while (level < line.Length && line[level] == MarkdownSyntax.HeadingMarker)
        {
            level++;
        }

        text = level < line.Length ? line[level..].Trim() : string.Empty;
        return level >= DocumentBlockLimits.MinHeadingLevel
            && level <= DocumentBlockLimits.MaxHeadingLevel
            && level < line.Length
            && char.IsWhiteSpace(line[level])
            && text.Length > 0;
    }

    private static bool TryListItem(string line, out ListKind kind, out int number, out string text)
    {
        number = DocumentBlockLimits.FirstListNumber;
        if (line.StartsWith(MarkdownSyntax.BulletMarker, StringComparison.Ordinal))
        {
            kind = ListKind.Bullet;
            text = line[MarkdownSyntax.BulletMarker.Length..].Trim();
            return text.Length > 0;
        }

        var digits = 0;
        while (digits < line.Length && digits < MarkdownSyntax.MaxNumberDigits && char.IsAsciiDigit(line[digits]))
        {
            digits++;
        }

        kind = ListKind.Numbered;
        var hasMarker = digits > 0
            && digits + 1 < line.Length
            && line[digits] == MarkdownSyntax.NumberedMarkerEnd
            && char.IsWhiteSpace(line[digits + 1]);
        text = hasMarker ? line[(digits + 1)..].Trim() : string.Empty;
        if (text.Length == 0)
        {
            return false;
        }

        number = int.Parse(line.AsSpan(0, digits), CultureInfo.InvariantCulture);
        return true;
    }
}

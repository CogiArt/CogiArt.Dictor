// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Documents;

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// The open paragraph or list while <see cref="MarkdownBlockParser"/> walks the lines, and the blocks finished so far.
/// </summary>
internal sealed class ParseState
{
    private readonly List<string> _paragraphLines = [];
    private readonly List<string> _listItems = [];
    private ListKind? _listKind;
    private int _listStart;

    internal List<DocumentBlock> Blocks { get; } = [];

    internal bool HasOpenParagraph => _paragraphLines.Count > 0;

    /// <param name="line">A trimmed line that is neither a heading, a list item, a table nor a page break</param>
    internal void AddText(string line)
    {
        if (_listKind is not null)
        {
            _listItems[^1] = _listItems[^1] + MarkdownSyntax.LineJoiner + line;
            return;
        }

        _paragraphLines.Add(line);
    }

    /// <param name="kind">Bullet or numbered; another kind than the open list starts a new list</param>
    /// <param name="number">The number of a numbered item; the first item of a list sets its start</param>
    /// <param name="text">The item text with its inline markup</param>
    internal void AddListItem(ListKind kind, int number, string text)
    {
        FlushParagraph();
        if (_listKind != kind)
        {
            FlushList();
            _listKind = kind;
            _listStart = number;
        }

        _listItems.Add(text);
    }

    internal void FlushAll()
    {
        FlushParagraph();
        FlushList();
    }

    private void FlushParagraph()
    {
        if (_paragraphLines.Count == 0)
        {
            return;
        }

        Blocks.Add(new ParagraphBlock(MarkdownInlineParser.Parse(string.Join(MarkdownSyntax.LineJoiner, _paragraphLines))));
        _paragraphLines.Clear();
    }

    private void FlushList()
    {
        if (_listKind is not { } kind)
        {
            return;
        }

        Blocks.Add(new ListBlock(kind, _listItems.Select(item => new ListItem(MarkdownInlineParser.Parse(item))).ToList(), _listStart));
        _listItems.Clear();
        _listKind = null;
    }
}

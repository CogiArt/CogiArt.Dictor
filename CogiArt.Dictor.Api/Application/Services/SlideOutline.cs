// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Text;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Writes the plain-text outline of a deck for a tool that reads a PowerPoint draft: one block per slide, separated by a blank line,
/// with the numbered title (<c>1. Title</c>), the subtitle, bullets as <c>- </c> and <c>  - </c>, column headings, table rows as
/// <c>cell | cell</c> and the speaker notes after <c>Notes: </c>. Only built for the view; never stored as the body of a draft.
/// </summary>
public static class SlideOutline
{
    private const string SlideSeparator = "\n\n";
    private const char LineBreak = '\n';
    private const string Indent = "   ";
    private const string MainBullet = "- ";
    private const string SubBullet = "  - ";
    private const string CellSeparator = " | ";
    private const string HeadingEnd = ":";
    private const string NotesLabel = "Notes: ";
    private const string NumberFormat = "{0}. {1}";

    /// <param name="slides">The checked slides of a deck</param>
    public static string Write(IReadOnlyList<SlidePlan> slides) =>
        string.Join(SlideSeparator, slides.Select((slide, index) => Slide(slide, index + 1)));

    private static string Slide(SlidePlan slide, int number)
    {
        var lines = new List<string> { string.Format(CultureInfo.InvariantCulture, NumberFormat, number, slide.Title) };
        if (slide.Subtitle is { Length: > 0 } subtitle)
        {
            lines.Add(Indent + subtitle);
        }

        if (slide.Bullets is { } bullets)
        {
            lines.AddRange(Bullets(bullets));
        }

        foreach (var column in new[] { slide.Left, slide.Right })
        {
            if (column is null)
            {
                continue;
            }

            if (column.Heading is { Length: > 0 } heading)
            {
                lines.Add(Indent + heading + HeadingEnd);
            }

            lines.AddRange(Bullets(column.Bullets));
        }

        if (slide.Layout == SlideLayout.Table && slide.Columns is { } headers)
        {
            lines.Add(Indent + string.Join(CellSeparator, headers));
            lines.AddRange((slide.Rows ?? []).Select(row => Indent + string.Join(CellSeparator, row.Select(cell => cell ?? string.Empty))));
        }

        if (slide.Notes is { Length: > 0 } notes)
        {
            var noteLines = notes.Split(LineBreak, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            lines.Add(Indent + NotesLabel + string.Join(LineBreak + Indent, noteLines));
        }

        return string.Join(LineBreak, lines);
    }

    private static IEnumerable<string> Bullets(IEnumerable<SlideBullet> bullets) =>
        bullets.Select(bullet => Indent + (bullet.Level == 0 ? MainBullet : SubBullet) + bullet.Text);
}

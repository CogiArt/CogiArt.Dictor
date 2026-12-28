// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Wordprocessing;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Documents;

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// Turns document blocks into Word body elements: headings with the heading styles, paragraphs, list items with their numbering,
/// tables with a bold, repeated header row and page breaks. The last item of a list is followed by the space of a paragraph. Every text passes <see cref="XmlTextSanitizer"/>.
/// </summary>
/// <param name="numbering">Hands out the numbering ids of the lists in this document</param>
internal sealed class WordBlockWriter(WordNumbering numbering)
{
    /// <param name="blocks">The body blocks in order</param>
    internal IEnumerable<OpenXmlElement> Write(IEnumerable<DocumentBlock> blocks) => blocks.SelectMany(WriteBlock);

    /// <param name="runs">The formatted runs of one paragraph</param>
    /// <param name="styleId">The paragraph style</param>
    internal static Paragraph Paragraph(IEnumerable<InlineRun> runs, string styleId) =>
        WithRuns(new ParagraphProperties(new ParagraphStyleId { Val = styleId }), runs);

    private IEnumerable<OpenXmlElement> WriteBlock(DocumentBlock block) => block switch
    {
        HeadingBlock heading => [Paragraph(heading.Runs, WordStyleIds.ForHeading(heading.Level))],
        ParagraphBlock paragraph => [Paragraph(paragraph.Runs, WordStyleIds.Normal)],
        ListBlock list => WriteList(list),
        TableBlock table => [WriteTable(table)],
        PageBreakBlock => [new Paragraph(new Run(new Break { Type = BreakValues.Page }))],
        _ => throw new ArgumentOutOfRangeException(nameof(block), block.GetType().Name, "Unknown document block."),
    };

    private IEnumerable<OpenXmlElement> WriteList(ListBlock list)
    {
        var instanceId = numbering.NextInstanceId(list.Kind, list.Start);
        var styleId = list.Kind == ListKind.Bullet ? WordStyleIds.ListBullet : WordStyleIds.ListNumber;
        var items = list.Items
            .Select(item => WithRuns(
                new ParagraphProperties(new ParagraphStyleId { Val = styleId }, WordNumbering.ItemProperties(instanceId)),
                item.Runs))
            .ToList();
        items.LastOrDefault()?.ParagraphProperties!.Append(
            new SpacingBetweenLines { After = WordLayout.ParagraphAfterTwips.ToString() });
        return items;
    }

    private static Table WriteTable(TableBlock table)
    {
        var columnCount = Math.Max(1, table.Header.Cells.Count);
        var columnWidth = WordLayout.TextWidthTwips / columnCount;
        var grid = new TableGrid(Enumerable.Range(0, columnCount).Select(_ => new GridColumn { Width = columnWidth.ToString() }));
        var element = new Table(
            new TableProperties(
                new TableStyle { Val = WordStyleIds.TableGrid },
                new TableWidth { Width = (columnWidth * columnCount).ToString(), Type = TableWidthUnitValues.Dxa }),
            grid);

        element.Append(WriteRow(table.Header, columnCount, columnWidth, isHeader: true));
        foreach (var row in table.Rows)
        {
            element.Append(WriteRow(row, columnCount, columnWidth, isHeader: false));
        }

        return element;
    }

    private static DocumentFormat.OpenXml.Wordprocessing.TableRow WriteRow(
        Domain.Models.Documents.TableRow row, int columnCount, int columnWidth, bool isHeader)
    {
        var element = new DocumentFormat.OpenXml.Wordprocessing.TableRow();
        if (isHeader)
        {
            element.Append(new TableRowProperties(new TableHeader()));
        }

        for (var column = 0; column < columnCount; column++)
        {
            IEnumerable<InlineRun> runs = column < row.Cells.Count ? row.Cells[column] : [];
            if (isHeader)
            {
                runs = runs.Select(run => run with { Style = run.Style | InlineStyle.Bold });
            }

            element.Append(new TableCell(
                new TableCellProperties(new TableCellWidth { Width = columnWidth.ToString(), Type = TableWidthUnitValues.Dxa }),
                Paragraph(runs, WordStyleIds.Normal)));
        }

        return element;
    }

    private static Paragraph WithRuns(ParagraphProperties properties, IEnumerable<InlineRun> runs) =>
        new(new OpenXmlElement[] { properties }.Concat(runs.Select(Run)));

    private static Run Run(InlineRun run)
    {
        var element = new Run();
        if (run.Style != InlineStyle.None)
        {
            element.Append(RunProperties(run.Style));
        }

        element.Append(new Text(XmlTextSanitizer.Clean(run.Text)) { Space = SpaceProcessingModeValues.Preserve });
        return element;
    }

    private static RunProperties RunProperties(InlineStyle style)
    {
        var properties = new RunProperties();
        if (style.HasFlag(InlineStyle.Bold))
        {
            properties.Append(new Bold());
        }

        if (style.HasFlag(InlineStyle.Italic))
        {
            properties.Append(new Italic());
        }

        if (style.HasFlag(InlineStyle.Underline))
        {
            properties.Append(new Underline { Val = UnderlineValues.Single });
        }

        return properties;
    }
}

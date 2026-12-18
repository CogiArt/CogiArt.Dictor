// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using A = DocumentFormat.OpenXml.Drawing;
using P = DocumentFormat.OpenXml.Presentation;

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// Writes the table of a table slide as a graphic frame with an <c>a:tbl</c>, formatted explicitly per cell (violet header with bold
/// white text, banded rows, thin borders) and without a table style id, so every viewer draws it the same. Cells hold text only; an
/// empty cell stays empty. Columns share the content width equally; the font step is the largest whose estimated row heights fit the
/// body area.
/// </summary>
internal static class PowerPointTableWriter
{
    private const string TableName = "Table";
    private const string TableUri = "http://schemas.openxmlformats.org/drawingml/2006/table";
    private const int BorderWidthEmu = 6350;
    private const double CellSideInsetPoints = 7.2;
    private const double CellTopBottomInsetPoints = 3.6;

    /// <param name="headers">The column headers</param>
    /// <param name="rows">The data rows, one text or null per column</param>
    /// <param name="language">The language tag of the text</param>
    /// <param name="id">The shape id of the frame</param>
    public static P.GraphicFrame Build(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string?>> rows, string language, uint id)
    {
        var box = PowerPointBoxes.Body;
        var columnWidth = box.Width / Math.Max(1, headers.Count);
        var textWidth = (columnWidth / SlideBox.EmuPerPoint) - (2 * CellSideInsetPoints);
        var allRows = new List<IReadOnlyList<string?>> { headers };
        allRows.AddRange(rows);
        var size = SlideTextFit.Choose(
            SlideTextFit.TableSteps,
            candidate => allRows.Sum(row => RowHeightPoints(row, textWidth, candidate)) <= box.HeightPoints);

        var grid = new A.TableGrid();
        for (var index = 0; index < headers.Count; index++)
        {
            grid.Append(new A.GridColumn { Width = index == headers.Count - 1 ? box.Width - (columnWidth * index) : columnWidth });
        }

        var table = new A.Table(new A.TableProperties { FirstRow = true, BandRow = true }, grid);
        long height = 0;
        for (var index = 0; index < allRows.Count; index++)
        {
            var rowHeight = (long)Math.Ceiling(RowHeightPoints(allRows[index], textWidth, size) * SlideBox.EmuPerPoint);
            height += rowHeight;
            var row = new A.TableRow { Height = rowHeight };
            foreach (var cell in allRows[index])
            {
                row.Append(Cell(cell, language, size, index));
            }

            table.Append(row);
        }

        return new P.GraphicFrame(
            new P.NonVisualGraphicFrameProperties(
                new P.NonVisualDrawingProperties { Id = id, Name = TableName },
                new P.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks { NoGrouping = true }),
                new P.ApplicationNonVisualDrawingProperties()),
            new P.Transform(new A.Offset { X = box.X, Y = box.Y }, new A.Extents { Cx = box.Width, Cy = height }),
            new A.Graphic(new A.GraphicData(table) { Uri = TableUri }));
    }

    private static double RowHeightPoints(IReadOnlyList<string?> row, double textWidth, int size) =>
        SlideTextFit.Height(row.Max(cell => SlideTextFit.Lines(cell ?? string.Empty, textWidth, size)), size) + (2 * CellTopBottomInsetPoints);

    private static A.TableCell Cell(string? text, string language, int size, int rowIndex)
    {
        var header = rowIndex == 0;
        var fill = header ? PowerPointTheme.Accent1 : rowIndex % 2 == 0 ? PowerPointTheme.Light2 : PowerPointTheme.Light1;
        var paragraph = text is { Length: > 0 }
            ? PowerPointShapes.Paragraph(text, language, size, bold: header, color: header ? PowerPointTheme.Light1 : PowerPointTheme.Dark1)
            : PowerPointShapes.Empty();
        return new A.TableCell(
            new A.TextBody(new A.BodyProperties(), new A.ListStyle(), paragraph),
            new A.TableCellProperties(
                new A.LeftBorderLineProperties(Border()) { Width = BorderWidthEmu },
                new A.RightBorderLineProperties(Border()) { Width = BorderWidthEmu },
                new A.TopBorderLineProperties(Border()) { Width = BorderWidthEmu },
                new A.BottomBorderLineProperties(Border()) { Width = BorderWidthEmu },
                new A.SolidFill(new A.RgbColorModelHex { Val = fill }))
            {
                Anchor = A.TextAnchoringTypeValues.Center,
            });
    }

    private static A.SolidFill Border() => new(new A.RgbColorModelHex { Val = PowerPointTheme.Accent1 });
}

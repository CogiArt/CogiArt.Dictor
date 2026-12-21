// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// Builds an Excel workbook in code from checked sheets: per sheet a bold header row that stays frozen and repeats on every printed
/// page, an auto filter over header and data, column widths from the content, number formats per column type, and, when a column asks
/// for it, a bold total row whose cells hold a <c>SUM</c> formula together with the value the server computed (so a viewer that does
/// not recalculate shows the right number). A cell of a product column holds a <c>ROUND(left*right,2)</c> formula over the two source
/// cells of its row together with the value the server computed; the formula is built only from cell references, never from text of
/// the model. Every text is an inline string and never a formula; a text that starts like a formula, a header included, also gets
/// Excel's quote prefix (a header keeps its bold font). Landscape, fitted to the page width. Part ids, zip entries and core property
/// timestamps are fixed, so the same sheets at the same clock time give the same bytes. Every result passes <see cref="OpenXmlValidationGate"/>.
/// </summary>
/// <param name="time">Supplies the UTC time of the core properties</param>
/// <param name="validationGate">Rejects a workbook with Open XML validation errors</param>
public sealed class ExcelWorkbookRenderer(TimeProvider time, OpenXmlValidationGate validationGate) : IWorkbookRenderer
{
    private const string WorkbookPartId = "rIdWorkbook";
    private const string WorkbookContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml";
    private const string StylesPartId = "rIdStyles";
    private const string SheetPartIdPrefix = "rIdSheet";
    private const string CorePropertiesPartId = "rIdCore";
    private const string CorePropertiesContentType = "application/vnd.openxmlformats-package.core-properties+xml";
    private const string FilterDatabaseName = "_xlnm._FilterDatabase";
    private const string PrintTitlesName = "_xlnm.Print_Titles";
    private const string HeaderRowReference = "$1:$1";
    private const string SheetReferenceSeparator = "!";
    private const string NameQuote = "'";
    private const string EscapedNameQuote = "''";
    private const string SumFormula = "SUM({0})";
    private const string ProductFormula = "ROUND({0}*{1},{2})";
    private const string NumberPattern = "0.############################";
    private const string TrueValue = "1";
    private const string FalseValue = "0";
    private const string IsoDateFormat = "yyyy-MM-dd";
    private const int HeaderRow = 1;
    private const int FirstDataRow = 2;
    private const int FirstColumn = 0;
    private const double DefaultRowHeight = 15;
    private const double SideMarginInches = 0.5;
    private const double TopBottomMarginInches = 0.75;
    private const double HeaderFooterMarginInches = 0.3;
    private const uint A4PaperSize = 9;
    private const uint FitOnePageWide = 1;
    private const uint AnyNumberOfPagesHigh = 0;

    private static readonly DateTime SerialDateZero = new(1899, 12, 30, 0, 0, 0, DateTimeKind.Unspecified);
    private static readonly char[] FormulaStarts = ['=', '+', '-', '@', '\t', '\r'];

    /// <param name="title">The workbook title (core properties)</param>
    /// <param name="sheets">The checked sheets, at least one</param>
    /// <param name="culture">The culture of the document (date order, number format, label of the total row)</param>
    /// <returns>The bytes of a valid .xlsx file</returns>
    public byte[] Render(string title, IReadOnlyList<SheetPlan> sheets, DocumentCulture culture)
    {
        var styles = new ExcelStyles(culture);
        var totalLabel = culture.Labels.Total;
        using var stream = new MemoryStream();
        using (var document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
        {
            var workbookPart = document.AddNewPart<WorkbookPart>(WorkbookContentType, WorkbookPartId);
            var sheetList = new Sheets();
            var definedNames = new DefinedNames();
            for (var index = 0; index < sheets.Count; index++)
            {
                var sheet = sheets[index];
                var partId = SheetPartIdPrefix + (index + 1).ToString(CultureInfo.InvariantCulture);
                workbookPart.AddNewPart<WorksheetPart>(partId).Worksheet = BuildWorksheet(sheet, styles, culture, totalLabel, index == 0);
                sheetList.Append(new Sheet { Name = sheet.Name, SheetId = (uint)(index + 1), Id = partId });
                definedNames.Append(
                    new DefinedName(SheetReference(sheet.Name, ExcelCellReference.AbsoluteRange(
                        FirstColumn, HeaderRow, sheet.Columns.Count - 1, HeaderRow + sheet.Rows.Count)))
                    {
                        Name = FilterDatabaseName,
                        LocalSheetId = (uint)index,
                        Hidden = true,
                    },
                    new DefinedName(SheetReference(sheet.Name, HeaderRowReference)) { Name = PrintTitlesName, LocalSheetId = (uint)index });
            }

            workbookPart.AddNewPart<WorkbookStylesPart>(StylesPartId).Stylesheet = styles.Build();
            workbookPart.Workbook = new Workbook(new BookViews(new WorkbookView()), sheetList, definedNames);

            var core = document.AddNewPart<CoreFilePropertiesPart>(CorePropertiesContentType, CorePropertiesPartId);
            using var coreStream = new MemoryStream(CorePropertiesXml.Write(title, time.GetUtcNow()));
            core.FeedData(coreStream);
        }

        var bytes = DeterministicZip.Normalize(stream.ToArray());
        validationGate.EnsureValidWorkbook(bytes);
        return bytes;
    }

    private static Worksheet BuildWorksheet(SheetPlan sheet, ExcelStyles styles, DocumentCulture culture, string totalLabel, bool selected)
    {
        var lastColumn = sheet.Columns.Count - 1;
        var lastDataRow = HeaderRow + sheet.Rows.Count;
        var hasTotalRow = SheetCalculator.HasTotalRow(sheet);
        var lastRow = hasTotalRow ? lastDataRow + 1 : lastDataRow;
        var firstDataCell = ExcelCellReference.Cell(FirstColumn, FirstDataRow);

        var data = new SheetData(HeaderRowOf(sheet, styles));
        for (var index = 0; index < sheet.Rows.Count; index++)
        {
            data.Append(DataRow(sheet, sheet.Rows[index], FirstDataRow + index, styles));
        }

        if (hasTotalRow)
        {
            data.Append(TotalRow(sheet, lastDataRow + 1, lastDataRow, styles, totalLabel));
        }

        var view = new SheetView(
            new Pane
            {
                VerticalSplit = HeaderRow,
                TopLeftCell = firstDataCell,
                ActivePane = PaneValues.BottomLeft,
                State = PaneStateValues.Frozen,
            },
            new Selection
            {
                Pane = PaneValues.BottomLeft,
                ActiveCell = firstDataCell,
                SequenceOfReferences = new ListValue<StringValue> { InnerText = firstDataCell },
            })
        { WorkbookViewId = 0U };
        if (selected)
        {
            view.TabSelected = true;
        }

        var widths = ExcelColumnWidths.Of(sheet, culture);
        return new Worksheet(
            new SheetProperties(new PageSetupProperties { FitToPage = true }),
            new SheetDimension { Reference = ExcelCellReference.Range(FirstColumn, HeaderRow, lastColumn, lastRow) },
            new SheetViews(view),
            new SheetFormatProperties { DefaultRowHeight = DefaultRowHeight },
            new Columns(widths.Select((width, index) => new Column
            {
                Min = (uint)(index + 1),
                Max = (uint)(index + 1),
                Width = width,
                CustomWidth = true,
            })),
            data,
            new AutoFilter { Reference = ExcelCellReference.Range(FirstColumn, HeaderRow, lastColumn, lastDataRow) },
            new PageMargins
            {
                Left = SideMarginInches,
                Right = SideMarginInches,
                Top = TopBottomMarginInches,
                Bottom = TopBottomMarginInches,
                Header = HeaderFooterMarginInches,
                Footer = HeaderFooterMarginInches,
            },
            new PageSetup
            {
                PaperSize = A4PaperSize,
                Orientation = OrientationValues.Landscape,
                FitToWidth = FitOnePageWide,
                FitToHeight = AnyNumberOfPagesHigh,
            });
    }

    private static Row HeaderRowOf(SheetPlan sheet, ExcelStyles styles) =>
        new(sheet.Columns.Select((column, index) => TextCell(
            ExcelCellReference.Cell(index, HeaderRow),
            column.Header,
            StartsLikeFormula(column.Header) ? styles.QuotedBoldText : styles.BoldText)))
        {
            RowIndex = HeaderRow,
        };

    private static Row DataRow(SheetPlan sheet, IReadOnlyList<SheetCell?> cells, int rowNumber, ExcelStyles styles)
    {
        var row = new Row { RowIndex = (uint)rowNumber };
        for (var index = 0; index < sheet.Columns.Count; index++)
        {
            if (cells[index] is not { } cell)
            {
                continue;
            }

            var column = sheet.Columns[index];
            var reference = ExcelCellReference.Cell(index, rowNumber);
            row.Append(column.Product is null
                ? DataCell(column, cell, reference, styles)
                : ProductCell(sheet, column, cell, reference, rowNumber, styles));
        }

        return row;
    }

    private static Cell DataCell(SheetColumn column, SheetCell cell, string reference, ExcelStyles styles) => column.Type switch
    {
        SheetColumnType.Text => TextCell(
            reference,
            cell.Text!,
            StartsLikeFormula(cell.Text!) ? styles.QuotedText : styles.ForColumn(column, bold: false)),
        SheetColumnType.Date => ValueCell(reference, SerialDate(cell.Text!), styles.ForColumn(column, bold: false)),
        SheetColumnType.Boolean => new Cell(new CellValue(cell.Flag == true ? TrueValue : FalseValue))
        {
            CellReference = reference,
            DataType = CellValues.Boolean,
        },
        _ => ValueCell(reference, Number(cell.Number!.Value), styles.ForColumn(column, bold: false)),
    };

    private static Cell ProductCell(SheetPlan sheet, SheetColumn column, SheetCell cell, string reference, int rowNumber, ExcelStyles styles)
    {
        var (left, right) = SheetCalculator.ProductSources(sheet, column);
        var formula = string.Format(
            CultureInfo.InvariantCulture,
            ProductFormula,
            ExcelCellReference.Cell(left, rowNumber),
            ExcelCellReference.Cell(right, rowNumber),
            SheetLimits.ProductDecimals);
        return new Cell(new CellFormula(formula), new CellValue(Number(cell.Number!.Value)))
        {
            CellReference = reference,
            StyleIndex = styles.ForColumn(column, bold: false),
        };
    }

    private static Row TotalRow(SheetPlan sheet, int rowNumber, int lastDataRow, ExcelStyles styles, string totalLabel)
    {
        var row = new Row { RowIndex = (uint)rowNumber };
        if (!sheet.Columns[FirstColumn].Total)
        {
            row.Append(TextCell(ExcelCellReference.Cell(FirstColumn, rowNumber), totalLabel, styles.BoldText));
        }

        for (var index = 0; index < sheet.Columns.Count; index++)
        {
            var column = sheet.Columns[index];
            if (!column.Total)
            {
                continue;
            }

            var range = ExcelCellReference.Range(index, FirstDataRow, index, lastDataRow);
            row.Append(new Cell(
                new CellFormula(string.Format(CultureInfo.InvariantCulture, SumFormula, range)),
                new CellValue(Number(SheetCalculator.ColumnTotal(sheet, index))))
            {
                CellReference = ExcelCellReference.Cell(index, rowNumber),
                StyleIndex = styles.ForColumn(column, bold: true),
            });
        }

        return row;
    }

    private static Cell TextCell(string reference, string text, uint style) =>
        new(new InlineString(new Text(XmlTextSanitizer.Clean(text)) { Space = SpaceProcessingModeValues.Preserve }))
        {
            CellReference = reference,
            DataType = CellValues.InlineString,
            StyleIndex = style,
        };

    private static bool StartsLikeFormula(string text) => XmlTextSanitizer.Clean(text).IndexOfAny(FormulaStarts) == 0;

    private static Cell ValueCell(string reference, string value, uint style) =>
        new(new CellValue(value)) { CellReference = reference, StyleIndex = style };

    private static string Number(decimal value) => value.ToString(NumberPattern, CultureInfo.InvariantCulture);

    private static string SerialDate(string isoDate)
    {
        var date = DateOnly.ParseExact(isoDate, IsoDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None);
        return ((int)(date.ToDateTime(TimeOnly.MinValue) - SerialDateZero).TotalDays).ToString(CultureInfo.InvariantCulture);
    }

    private static string SheetReference(string sheetName, string range) =>
        NameQuote + sheetName.Replace(NameQuote, EscapedNameQuote, StringComparison.Ordinal) + NameQuote + SheetReferenceSeparator + range;
}

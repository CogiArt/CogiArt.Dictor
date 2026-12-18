// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Security.Cryptography;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Exceptions;
using Klacks.Pennino.Api.Infrastructure.Documents;
using Klacks.Pennino.Api.Application.Services;
using Shouldly;

namespace Klacks.Pennino.Tests.Documents;

/// <summary>
/// The Excel workbook: valid Open XML, bold frozen header, auto filter, the total row with a SUM formula and the server's cached
/// value, product cells with a ROUND formula over their row and the cached server value, number formats per column type, text that looks like a formula stored as text (a header too, bold and quoted), and identical bytes for identical input.
/// </summary>
[TestFixture]
public class ExcelWorkbookRendererTests
{
    [Test]
    public void The_sample_workbook_passes_the_validator()
    {
        Should.NotThrow(() => new OpenXmlValidationGate().EnsureValidWorkbook(Render()));
    }

    [Test]
    public void A_damaged_workbook_is_refused_by_the_gate()
    {
        var bytes = Render();
        using var stream = new MemoryStream();
        stream.Write(bytes);
        using (var document = SpreadsheetDocument.Open(stream, isEditable: true))
        {
            var sheet = document.WorkbookPart!.WorksheetParts.First().Worksheet;
            sheet.InsertAt(new SheetData(), 0);
        }

        Should.Throw<DocumentValidationException>(() => new OpenXmlValidationGate().EnsureValidWorkbook(stream.ToArray()));
    }

    [Test]
    public void The_same_sheets_at_the_same_clock_time_give_identical_bytes()
    {
        SHA256.HashData(Render()).ShouldBe(SHA256.HashData(Render()));
    }

    [Test]
    public void The_header_row_is_bold_and_frozen_and_has_an_auto_filter_without_the_total_row()
    {
        using var document = Open(Render());
        var worksheet = Worksheet(document, 0);

        var pane = worksheet.Descendants<Pane>().Single();
        pane.State!.Value.ShouldBe(PaneStateValues.Frozen);
        pane.VerticalSplit!.Value.ShouldBe(1);
        pane.TopLeftCell!.Value.ShouldBe("A2");
        worksheet.Descendants<AutoFilter>().Single().Reference!.Value.ShouldBe("A1:F4");
        var header = Cell(worksheet, "A1");
        InlineText(header).ShouldBe("Posten");
        IsBold(document, header).ShouldBeTrue();
        worksheet.Descendants<PageSetup>().Single().Orientation!.Value.ShouldBe(OrientationValues.Landscape);
        worksheet.Descendants<PageSetupProperties>().Single().FitToPage!.Value.ShouldBeTrue();
    }

    [Test]
    public void The_total_row_has_a_sum_formula_with_the_cached_server_value_and_a_bold_label()
    {
        using var document = Open(Render());
        var worksheet = Worksheet(document, 0);

        var total = Cell(worksheet, "C5");
        total.CellFormula!.Text.ShouldBe("SUM(C2:C4)");
        total.CellValue!.Text.ShouldBe("2800.5");
        IsBold(document, total).ShouldBeTrue();
        InlineText(Cell(worksheet, "A5")).ShouldBe("Total");
        worksheet.Descendants<Cell>().Where(cell => cell.CellFormula is not null).Select(cell => cell.CellReference!.Value).ShouldBe(["C5"]);
    }

    [Test]
    public void A_total_over_a_column_with_empty_cells_sums_only_the_numbers()
    {
        using var document = Open(Render());
        var worksheet = Worksheet(document, 1);

        Cell(worksheet, "B4").CellValue!.Text.ShouldBe("2.5");
        Cell(worksheet, "B4").CellFormula!.Text.ShouldBe("SUM(B2:B3)");
        worksheet.Descendants<Cell>().Any(cell => cell.CellReference == "B3").ShouldBeFalse();
    }

    [Test]
    public void Number_formats_follow_the_column_types()
    {
        using var document = Open(Render());
        var worksheet = Worksheet(document, 0);

        FormatCode(document, Cell(worksheet, "C2")).ShouldBe("\"CHF \"#,##0.00");
        FormatCode(document, Cell(worksheet, "D2")).ShouldBe("dd.mm.yyyy");
        Cell(worksheet, "D2").CellValue!.Text.ShouldBe("46568");
        NumberFormatId(document, Cell(worksheet, "E2")).ShouldBe(10U);
        NumberFormatId(document, Cell(worksheet, "B2")).ShouldBe(3U);
        Cell(worksheet, "F2").DataType!.Value.ShouldBe(CellValues.Boolean);
        Cell(worksheet, "F2").CellValue!.Text.ShouldBe("1");
    }

    [Test]
    public void A_text_that_looks_like_a_formula_is_a_quoted_text_cell_without_formula()
    {
        using var document = Open(Render());
        var cell = Cell(Worksheet(document, 0), "A4");

        cell.DataType!.Value.ShouldBe(CellValues.InlineString);
        InlineText(cell).ShouldBe("=1+1");
        cell.CellFormula.ShouldBeNull();
        CellFormat(document, cell).QuotePrefix!.Value.ShouldBeTrue();
    }

    [Test]
    public void Sheet_names_and_print_titles_are_set_and_a_quote_in_a_name_is_escaped()
    {
        using var document = Open(Render());
        var workbook = document.WorkbookPart!.Workbook;

        workbook.Descendants<Sheet>().Select(sheet => sheet.Name!.Value).ShouldBe(["Kosten", "Ferien d'été", "Offerte"]);
        var names = workbook.Descendants<DefinedName>().Select(name => (name.Name!.Value, name.Text)).ToList();
        names.ShouldContain(("_xlnm.Print_Titles", "'Kosten'!$1:$1"));
        names.ShouldContain(("_xlnm._FilterDatabase", "'Ferien d''été'!$A$1:$B$3"));
    }

    [Test]
    public void A_product_cell_holds_a_round_formula_over_its_row_with_the_cached_server_value()
    {
        using var document = Open(Render());
        var worksheet = Worksheet(document, 2);

        Cell(worksheet, "D2").CellFormula!.Text.ShouldBe("ROUND(B2*C2,2)");
        Cell(worksheet, "D2").CellValue!.Text.ShouldBe("361.5");
        Cell(worksheet, "D4").CellFormula!.Text.ShouldBe("ROUND(B4*C4,2)");
        Cell(worksheet, "D4").CellValue!.Text.ShouldBe("50");
        Cell(worksheet, "D5").CellValue!.Text.ShouldBe("-2.51");
        Cell(worksheet, "B5").CellValue!.Text.ShouldBe("-3");
        FormatCode(document, Cell(worksheet, "D2")).ShouldBe("\"CHF \"#,##0.00");
        worksheet.Descendants<Cell>().Any(cell => cell.CellReference == "D6").ShouldBeFalse();
    }

    [Test]
    public void The_total_of_a_product_column_sums_the_server_amounts()
    {
        using var document = Open(Render());
        var worksheet = Worksheet(document, 2);

        var total = Cell(worksheet, "D7");
        total.CellFormula!.Text.ShouldBe("SUM(D2:D6)");
        total.CellValue!.Text.ShouldBe("498.99");
        worksheet.Descendants<CellFormula>().Select(formula => formula.Text)
            .ShouldBe(["ROUND(B2*C2,2)", "ROUND(B3*C3,2)", "ROUND(B4*C4,2)", "ROUND(B5*C5,2)", "SUM(D2:D6)"]);
    }

    [TestCase("=1+1")]
    [TestCase("+1")]
    [TestCase("-1")]
    [TestCase("@SUM(A1)")]
    [TestCase("\tx")]
    [TestCase("\rx")]
    [TestCase("\u0001=1+1")]
    public void A_header_that_starts_like_a_formula_gets_the_quote_prefix_and_stays_bold(string header)
    {
        var sheets = new[]
        {
            new SheetPlan("S", [new SheetColumn(header, SheetColumnType.Text, null, false), new SheetColumn("Plain", SheetColumnType.Text, null, false)], [[SheetCell.OfText("a"), SheetCell.OfText("b")]]),
        };
        using var document = Open(SampleSheets.Renderer().Render("T", sheets, DocumentCultures.For("de", "CH")));
        var worksheet = Worksheet(document, 0);

        CellFormat(document, Cell(worksheet, "A1")).QuotePrefix!.Value.ShouldBeTrue();
        IsBold(document, Cell(worksheet, "A1")).ShouldBeTrue();
        Cell(worksheet, "A1").CellFormula.ShouldBeNull();
        CellFormat(document, Cell(worksheet, "B1")).QuotePrefix.ShouldBeNull();
        IsBold(document, Cell(worksheet, "B1")).ShouldBeTrue();
    }

    [Test]
    public void A_data_text_that_starts_like_a_formula_after_dropped_control_characters_gets_the_quote_prefix()
    {
        var sheets = new[]
        {
            new SheetPlan("S", [new SheetColumn("H", SheetColumnType.Text, null, false)], [[SheetCell.OfText("\u0001=1+1")]]),
        };
        using var document = Open(SampleSheets.Renderer().Render("T", sheets, DocumentCultures.For("de", "CH")));
        var cell = Cell(Worksheet(document, 0), "A2");

        InlineText(cell).ShouldBe("=1+1");
        CellFormat(document, cell).QuotePrefix!.Value.ShouldBeTrue();
    }

    [Test]
    public void Formula_text_in_headers_or_model_cells_never_reaches_a_formula()
    {
        var answer = """{"action":"draft","templateKey":"sheet","fields":{"title":"T","sheets":[{"name":"S","columns":[{"header":"=HYPERLINK(\"http://x\")","type":"number"},{"header":"P","type":"number"},{"header":"=WEBSERVICE(1)","type":"number","product":["=HYPERLINK(\"http://x\")","P"]}],"rows":[[2,3,"=1+1"]]}]}}""";
        var sheets = Klacks.Pennino.Api.Application.Services.PlanAnswerParser.Parse(answer, "de").Plan!.Draft!.Fields.Sheets!;
        using var document = Open(SampleSheets.Renderer().Render("T", sheets, DocumentCultures.For("de", "CH")));
        var worksheet = Worksheet(document, 0);

        worksheet.Descendants<CellFormula>().Select(formula => formula.Text).ShouldBe(["ROUND(A2*B2,2)"]);
        Cell(worksheet, "C2").CellValue!.Text.ShouldBe("6");
        InlineText(Cell(worksheet, "A1")).ShouldBe("=HYPERLINK(\"http://x\")");
        CellFormat(document, Cell(worksheet, "A1")).QuotePrefix!.Value.ShouldBeTrue();
        IsBold(document, Cell(worksheet, "A1")).ShouldBeTrue();
        CellFormat(document, Cell(worksheet, "C1")).QuotePrefix!.Value.ShouldBeTrue();
        CellFormat(document, Cell(worksheet, "B1")).QuotePrefix.ShouldBeNull();
        Should.NotThrow(() => new OpenXmlValidationGate().EnsureValidWorkbook(SampleSheets.Renderer().Render("T", sheets, DocumentCultures.For("de", "CH"))));
    }

    private static byte[] Render() => SampleSheets.Renderer().Render("Kostenaufstellung Sommerfest", SampleSheets.Sheets(), DocumentCultures.For("de", "CH"));

    private static SpreadsheetDocument Open(byte[] bytes) => SpreadsheetDocument.Open(new MemoryStream(bytes), isEditable: false);

    private static Worksheet Worksheet(SpreadsheetDocument document, int index)
    {
        var workbookPart = document.WorkbookPart!;
        var sheet = workbookPart.Workbook.Descendants<Sheet>().ElementAt(index);
        return ((WorksheetPart)workbookPart.GetPartById(sheet.Id!.Value!)).Worksheet;
    }

    private static Cell Cell(Worksheet worksheet, string reference) =>
        worksheet.Descendants<Cell>().Single(cell => cell.CellReference == reference);

    private static string InlineText(Cell cell) => cell.InlineString!.Text!.Text;

    private static CellFormat CellFormat(SpreadsheetDocument document, Cell cell) =>
        document.WorkbookPart!.WorkbookStylesPart!.Stylesheet.CellFormats!.Elements<CellFormat>().ElementAt((int)(cell.StyleIndex?.Value ?? 0));

    private static bool IsBold(SpreadsheetDocument document, Cell cell)
    {
        var font = document.WorkbookPart!.WorkbookStylesPart!.Stylesheet.Fonts!.Elements<Font>().ElementAt((int)CellFormat(document, cell).FontId!.Value);
        return font.Elements<Bold>().Any();
    }

    private static uint NumberFormatId(SpreadsheetDocument document, Cell cell) => CellFormat(document, cell).NumberFormatId!.Value;

    private static string FormatCode(SpreadsheetDocument document, Cell cell)
    {
        var id = NumberFormatId(document, cell);
        return document.WorkbookPart!.WorkbookStylesPart!.Stylesheet.NumberingFormats!.Elements<NumberingFormat>()
            .Single(format => format.NumberFormatId! == id).FormatCode!.Value!;
    }
}

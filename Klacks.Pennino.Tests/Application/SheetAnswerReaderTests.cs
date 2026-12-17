// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Tests.Llm;
using Shouldly;

namespace Klacks.Pennino.Tests.Application;

/// <summary>
/// The typed JSON of an Excel answer: every column type with a matching and a wrong value, empty cells, the limits, Excel's
/// sheet-name rules, and that formula-looking text stays text. Also that a stored sheet reads back exactly like the model's answer.
/// </summary>
[TestFixture]
public class SheetAnswerReaderTests
{
    [Test]
    public void A_sheet_answer_gives_typed_columns_and_cells_and_no_body()
    {
        var draft = PlanAnswerParser.Parse(PlanAnswers.Sheet, "de").Plan!.Draft!;

        draft.TemplateKey.ShouldBe("sheet");
        draft.Body.ShouldBeEmpty();
        draft.Fields.Title.ShouldBe("Kostenaufstellung Sommerfest");
        var sheet = draft.Fields.Sheets!.Single();
        sheet.Name.ShouldBe("Kosten");
        sheet.Columns.Select(column => column.Type).ShouldBe(
        [
            SheetColumnType.Text, SheetColumnType.Integer, SheetColumnType.Currency, SheetColumnType.Date, SheetColumnType.Percent,
            SheetColumnType.Boolean,
        ]);
        sheet.Columns[2].Currency.ShouldBe("CHF");
        sheet.Columns[2].Total.ShouldBeTrue();
        sheet.Rows.Count.ShouldBe(3);
        sheet.Rows[0].ShouldBe([SheetCell.OfText("Miete"), SheetCell.OfNumber(1), SheetCell.OfNumber(800), SheetCell.OfText("2027-06-30"), SheetCell.OfNumber(0.3m), SheetCell.OfFlag(true)]);
        sheet.Rows[1][3].ShouldBeNull();
    }

    [Test]
    public void Formula_looking_text_stays_a_text_cell()
    {
        var sheet = PlanAnswerParser.Parse(PlanAnswers.Sheet, "de").Plan!.Draft!.Fields.Sheets!.Single();

        sheet.Rows[2][0].ShouldBe(SheetCell.OfText("=1+1"));
    }

    [Test]
    public void A_stored_sheet_reads_back_like_the_model_answer()
    {
        var fields = PlanAnswerParser.Parse(PlanAnswers.Sheet, "de").Plan!.Draft!.Fields;
        var stored = DraftFieldsJson.Write(fields);

        stored.ShouldContain("\"type\":\"currency\"");
        stored.ShouldContain("[\"Miete\",1,800,\"2027-06-30\",0.3,true]");
        var answer = $$$"""{"action":"draft","templateKey":"sheet","fields":{{{stored}}}}""";
        var again = PlanAnswerParser.Parse(answer, "de");

        again.Error.ShouldBeNull();
        again.Plan!.Draft!.Fields.Sheets!.Single().Rows.ShouldBe(fields.Sheets!.Single().Rows, ignoreOrder: false);
        DraftFieldsJson.Read(stored).Sheets!.Single().Columns.ShouldBe(fields.Sheets!.Single().Columns);
    }

    [TestCase("text", "1", "must be a string")]
    [TestCase("number", "\"12\"", "must be a JSON number")]
    [TestCase("number", "\"=1+1\"", "must be a JSON number")]
    [TestCase("integer", "1.5", "whole number")]
    [TestCase("currency", "\"CHF 800\"", "must be a JSON number")]
    [TestCase("percent", "true", "must be a JSON number")]
    [TestCase("date", "\"31.01.2027\"", "yyyy-MM-dd")]
    [TestCase("date", "\"1899-12-31\"", "yyyy-MM-dd")]
    [TestCase("boolean", "\"ja\"", "true, false or null")]
    [TestCase("number", "1e20", "must be a JSON number")]
    public void A_cell_that_does_not_match_its_column_type_is_refused(string type, string cell, string expected)
    {
        Error(Sheet($$"""[{"header":"A","type":"{{type}}"}]""", $"[[{cell}]]")).ShouldContain(expected);
    }

    [TestCase("text", "\"x\"")]
    [TestCase("number", "1.25")]
    [TestCase("integer", "3")]
    [TestCase("currency", "1200.5")]
    [TestCase("percent", "0.25")]
    [TestCase("date", "\"2027-01-31\"")]
    [TestCase("boolean", "false")]
    [TestCase("text", "null")]
    [TestCase("date", "null")]
    public void A_cell_of_its_column_type_or_null_is_taken(string type, string cell)
    {
        Error(Sheet($$"""[{"header":"A","type":"{{type}}"}]""", $"[[{cell}]]")).ShouldBeNull();
    }

    [Test]
    public void A_row_with_too_few_or_too_many_cells_is_refused()
    {
        Error(Sheet("""[{"header":"A","type":"text"},{"header":"B","type":"text"}]""", """[["x"]]""")).ShouldContain("exactly 2 values");
        Error(Sheet("""[{"header":"A","type":"text"}]""", """[["x","y"]]""")).ShouldContain("exactly 1 values");
    }

    [Test]
    public void An_unknown_column_type_and_a_total_on_a_text_column_are_refused()
    {
        Error(Sheet("""[{"header":"A","type":"formula"}]""", "[]")).ShouldContain("needs \"type\"");
        Error(Sheet("""[{"header":"A","type":"text","total":true}]""", "[]")).ShouldContain("cannot have a total");
        Error(Sheet("""[{"header":"A","type":"number","total":"yes"}]""", "[]")).ShouldContain("true or false");
    }

    [Test]
    public void A_bad_currency_code_is_refused()
    {
        Error(Sheet("""[{"header":"A","type":"currency","currency":"Franken"}]""", "[]")).ShouldContain("ISO code");
    }

    [TestCase("Kosten/2027")]
    [TestCase("A[1]")]
    [TestCase("Was?")]
    [TestCase("'Kosten")]
    [TestCase("history")]
    [TestCase("Ein Name der viel zu lang ist für Excel")]
    public void A_sheet_name_against_the_Excel_rules_is_refused(string name)
    {
        Error(Answer($$"""[{"name":"{{name}}","columns":[{"header":"A","type":"text"}],"rows":[]}]""")).ShouldNotBeNull();
    }

    [Test]
    public void Two_sheets_with_the_same_name_in_any_case_are_refused()
    {
        Error(Answer("""[{"name":"Kosten","columns":[{"header":"A","type":"text"}]},{"name":"KOSTEN","columns":[{"header":"A","type":"text"}]}]"""))
            .ShouldContain("used twice");
    }

    [Test]
    public void The_limits_of_sheets_columns_rows_and_text_are_enforced()
    {
        var sheet = """{"name":"S{0}","columns":[{"header":"A","type":"text"}]}""";
        var elevenSheets = "[" + string.Join(",", Enumerable.Range(1, SheetLimits.MaxSheets + 1).Select(index => sheet.Replace("{0}", index.ToString()))) + "]";
        Error(Answer(elevenSheets)).ShouldContain("at most 10");

        var columns = "[" + string.Join(",", Enumerable.Repeat("""{"header":"A","type":"text"}""", SheetLimits.MaxColumns + 1)) + "]";
        Error(Sheet(columns, "[]")).ShouldContain("1 to 50");
        Error(Sheet("[]", "[]")).ShouldContain("1 to 50");

        var rows = "[" + string.Join(",", Enumerable.Repeat("""["x"]""", SheetLimits.MaxRows + 1)) + "]";
        Error(Sheet("""[{"header":"A","type":"text"}]""", rows)).ShouldContain("at most 2000 rows");

        var longText = new string('x', SheetLimits.CellTextMaxLength + 1);
        Error(Sheet("""[{"header":"A","type":"text"}]""", $"[[\"{longText}\"]]")).ShouldContain("longer than 1000");
    }

    [Test]
    public void A_sheet_answer_without_sheets_or_title_is_refused()
    {
        Error("""{"action":"draft","templateKey":"sheet","fields":{"title":"T"}}""").ShouldContain("\"sheets\"");
        Error("""{"action":"draft","templateKey":"sheet","fields":{"title":"T","sheets":[]}}""").ShouldContain("\"sheets\"");
        Error("""{"action":"draft","templateKey":"sheet","fields":{"sheets":[{"name":"A","columns":[{"header":"A","type":"text"}]}]}}""")
            .ShouldContain("\"title\"");
    }

    [Test]
    public void Unknown_keys_of_a_sheet_and_a_column_are_dropped()
    {
        var answer = Answer("""[{"name":"A","formula":"=SUM(A1)","columns":[{"header":"A","type":"number","formula":"=A1*2"}],"rows":[[1]]}]""");

        PlanAnswerParser.Parse(answer, "de").Plan!.Draft!.Fields.Sheets!.Single().Columns.Single()
            .ShouldBe(new SheetColumn("A", SheetColumnType.Number, null, false));
    }

    private static string Sheet(string columns, string rows) =>
        Answer($$"""[{"name":"Tabelle","columns":{{columns}},"rows":{{rows}}}]""");

    private static string Answer(string sheets) =>
        $$$"""{"action":"draft","templateKey":"sheet","language":"de","fields":{"title":"Test","sheets":{{{sheets}}}}}""";

    private static string? Error(string answer) => PlanAnswerParser.Parse(answer, "de").Error;
}

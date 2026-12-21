// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Tests.Llm;
using Shouldly;

namespace CogiArt.Dictor.Tests.Application;

/// <summary>
/// Product columns of a sheet: the server computes every amount from its two source columns with decimal arithmetic, rounds to two
/// decimals half away from zero, keeps empty rows empty, takes negative quantities as credit lines, replaces a wrong product of the
/// model with its own value (and counts it), and refuses product declarations that do not name two other numeric columns.
/// </summary>
[TestFixture]
public class SheetProductTests
{
    [Test]
    public void The_server_computes_every_amount_and_a_wrong_model_product_loses()
    {
        var result = PlanAnswerParser.Parse(PlanAnswers.ProductSheet, "de");
        var sheet = result.Plan!.Draft!.Fields.Sheets!.Single();

        sheet.Rows.Select(row => row[3]?.Number).ShouldBe([361.50m, 90.00m, 50.00m, -2.51m, null]);
        result.IgnoredComputedValues.ShouldBe(2);
        SheetCalculator.ColumnTotal(sheet, 3).ShouldBe(498.99m);
    }

    [TestCase(1.5, 33.335, 50.00)]
    [TestCase(3, 0.835, 2.51)]
    [TestCase(-3, 0.835, -2.51)]
    [TestCase(0.5, 0.01, 0.01)]
    [TestCase(0, 120.5, 0)]
    public void A_product_is_rounded_to_two_decimals_half_away_from_zero(decimal left, decimal right, decimal expected)
    {
        SheetCalculator.Product(left, right).ShouldBe(expected);
    }

    [Test]
    public void A_product_beyond_the_largest_number_is_refused_and_does_not_overflow()
    {
        SheetCalculator.Product(1_000_000_000_000_000m, 1_000_000_000_000_000m).ShouldBeNull();
        SheetCalculator.Product(0.000_000_000_000_000_000_1m, 1_000_000_000_000_000m).ShouldBe(0m);

        Error(Sheet(Columns, "[[1000000000000000,1000000000000000,null]]")).ShouldContain("larger than");
    }

    [Test]
    public void An_empty_source_leaves_the_product_cell_empty()
    {
        var sheet = Parse(Sheet(Columns, "[[null,45,null],[2,null,null],[null,null,null]]")).Plan!.Draft!.Fields.Sheets!.Single();

        sheet.Rows.ShouldAllBe(row => row[2] == null);
    }

    [Test]
    public void A_model_value_in_a_product_cell_with_an_empty_source_is_refused_so_no_amount_is_lost()
    {
        Error(Sheet(Columns, "[[null,null,800]]")).ShouldContain("give both values");
    }

    [Test]
    public void A_model_value_of_any_type_in_a_computed_cell_is_ignored_and_counted()
    {
        var result = Parse(Sheet(Columns, """[[2,45,"=HYPERLINK(\"http://x\")"],[1,10,true]]"""));

        result.Error.ShouldBeNull();
        result.IgnoredComputedValues.ShouldBe(2);
        result.Plan!.Draft!.Fields.Sheets!.Single().Rows.Select(row => row[2]).ShouldBe([SheetCell.OfNumber(90m), SheetCell.OfNumber(10m)]);
    }

    [TestCase("""["Menge"]""", "exactly 2 columns")]
    [TestCase("""["Menge","Preis","Menge"]""", "exactly 2 columns")]
    [TestCase("\"Menge*Preis\"", "exactly 2 columns")]
    [TestCase("""["Menge",""]""", "exactly 2 columns")]
    [TestCase("""["Menge","Unbekannt"]""", "two other columns")]
    [TestCase("""["Menge","Betrag"]""", "two other columns")]
    [TestCase("""["Menge","Name"]""", "two other columns")]
    public void A_product_that_does_not_name_two_other_numeric_columns_is_refused(string product, string expected)
    {
        var columns = $$"""[{"header":"Name","type":"text"},{"header":"Menge","type":"number"},{"header":"Preis","type":"currency"},{"header":"Betrag","type":"currency","product":{{product}}}]""";

        Error(Sheet(columns, "[]")).ShouldContain(expected);
    }

    [Test]
    public void A_header_used_twice_or_a_product_of_a_product_is_refused()
    {
        Error(Sheet(
                """[{"header":"Menge","type":"number"},{"header":"Menge","type":"number"},{"header":"Preis","type":"number"},{"header":"Betrag","type":"number","product":["Menge","Preis"]}]""",
                "[]"))
            .ShouldContain("two other columns");
        Error(Sheet(
                """[{"header":"A","type":"number"},{"header":"B","type":"number"},{"header":"C","type":"number","product":["A","B"]},{"header":"D","type":"number","product":["A","C"]}]""",
                "[]"))
            .ShouldContain("two other columns");
    }

    [TestCase("integer")]
    [TestCase("text")]
    [TestCase("percent")]
    public void A_product_column_must_be_number_or_currency(string type)
    {
        Error(Sheet($$"""[{"header":"Menge","type":"number"},{"header":"Preis","type":"number"},{"header":"Betrag","type":"{{type}}","product":["Menge","Preis"]}]""", "[]"))
            .ShouldContain("number or currency");
    }

    [Test]
    public void A_stored_product_sheet_reads_back_with_the_same_amounts()
    {
        var fields = Parse(PlanAnswers.ProductSheet).Plan!.Draft!.Fields;
        var stored = DraftFieldsJson.Write(fields);

        stored.ShouldContain("\"product\":[\"Menge\",\"Preis\"]");
        stored.ShouldContain("[\"Tisch\",3,120.5,361.5]");
        var again = Parse($$$"""{"action":"draft","templateKey":"sheet","fields":{{{stored}}}}""");
        again.Plan!.Draft!.Fields.Sheets!.Single().Rows.ShouldBe(fields.Sheets!.Single().Rows, ignoreOrder: false);
        DraftFieldsJson.Read(stored).Sheets!.Single().Columns[3].Product.ShouldBe(["Menge", "Preis"]);
    }

    private const string Columns =
        """[{"header":"Menge","type":"number"},{"header":"Preis","type":"currency"},{"header":"Betrag","type":"currency","product":["Menge","Preis"],"total":true}]""";

    private static string Sheet(string columns, string rows) =>
        $$$"""{"action":"draft","templateKey":"sheet","language":"de","fields":{"title":"Test","sheets":[{"name":"Tabelle","columns":{{{columns}}},"rows":{{{rows}}}}]}}""";

    private static PlanParseResult Parse(string answer) => PlanAnswerParser.Parse(answer, "de");

    private static string? Error(string answer) => Parse(answer).Error;
}

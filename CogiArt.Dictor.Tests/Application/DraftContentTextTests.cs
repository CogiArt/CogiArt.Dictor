// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Confirm;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Orders;
using Shouldly;

namespace CogiArt.Dictor.Tests.Application;

/// <summary>
/// The text of the confirmation holds everything the draft holds: each text, price, quantity and cell.
/// </summary>
[TestFixture]
public class DraftContentTextTests
{
    private static readonly SlideBullet[] Bullets = [new("x", 0), new("x", 1)];

    private static readonly DraftFields Full = new()
    {
        Title = "x",
        Subtitle = "x",
        Salutation = "x",
        Closing = "x",
        ValidUntil = "x",
        PaymentTerms = "x",
        Currency = "EUR",
        Positions = [new("x", 3, "x", 1200.5m, 9999)],
        Sheets =
        [
            new(
                "x",
                [new("x", SheetColumnType.Text, null, false), new("x", SheetColumnType.Percent, null, false), new("x", SheetColumnType.Currency, "CHF", true, ["x", "x"])],
                [[SheetCell.OfText("x"), SheetCell.OfNumber(0.25m), SheetCell.OfNumber(77.35m)], [null, null, null]]),
        ],
        Slides = [new(SlideLayout.Title, "x", "x", Bullets, new("x", Bullets), new("x", Bullets), ["x", "x"], [["x", null]], "x")],
    };

    [Test]
    public void Every_text_of_every_field_is_shown()
    {
        var count = 0;
        var fields = DraftFieldTexts.Map(Full, _ => $"text{++count:D3}");

        var shown = DraftContentText.Of(new Draft { Subject = "Subject", Body = "Body" }, fields);

        count.ShouldBeGreaterThan(20);
        Enumerable.Range(1, count).Where(number => !shown.Contains($"text{number:D3}", StringComparison.Ordinal)).ShouldBeEmpty();
        shown.ShouldContain("Body");
    }

    [Test]
    public void Prices_totals_and_cells_are_shown_as_the_file_holds_them()
    {
        var shown = DraftContentText.Of(new Draft(), Full);

        foreach (var part in new[] { "3 x × 1200.50", "| EUR 3601.50", "25 %", "77.35", "CHF", "Σ EUR 3601.50", "Σ x: CHF 77.35" })
        {
            shown.ShouldContain(part);
        }
    }

    [Test]
    public void A_table_ends_with_the_totals_of_its_file()
    {
        var sheet = new SheetPlan(
            "Hours",
            [
                new("Work", SheetColumnType.Text, null, false),
                new("Hours", SheetColumnType.Number, null, true),
                new("Rate", SheetColumnType.Currency, "CHF", false),
                new("Amount", SheetColumnType.Currency, "CHF", true, ["Hours", "Rate"]),
            ],
            [
                [SheetCell.OfText("A"), SheetCell.OfNumber(1.5m), SheetCell.OfNumber(33m), SheetCell.OfNumber(49.5m)],
                [SheetCell.OfText("B"), SheetCell.OfNumber(1m), SheetCell.OfNumber(35m), SheetCell.OfNumber(35m)],
                [SheetCell.OfText("C"), null, null, null],
            ]);

        DraftContentText.Of(new Draft(), new DraftFields { Sheets = [sheet] }).Split('\n').ShouldBe(
        [
            "Hours",
            "Work | Hours | Rate (CHF) | Amount (CHF, Hours × Rate)",
            "A | 1.5 | 33.00 | 49.50",
            "B | 1 | 35.00 | 35.00",
            "C | – | – | –",
            "Σ Hours: 2.5",
            "Σ Amount: CHF 84.50",
        ]);
        SheetCalculator.ColumnTotal(sheet, 3).ShouldBe(84.5m);
    }

    [Test]
    public void A_date_cell_is_not_shown_in_the_iso_form()
    {
        var sheet = new SheetPlan("Dates", [new("Due", SheetColumnType.Date, null, false)], [[SheetCell.OfText("2026-12-31")]]);

        var shown = DraftContentText.Of(new Draft(), new DraftFields { Sheets = [sheet] });

        shown.ShouldBe("Dates\nDue\nDec 31, 2026");
    }

    [Test]
    public void A_table_without_rows_has_no_totals_like_its_file()
    {
        var sheet = new SheetPlan("Empty", [new("Amount", SheetColumnType.Currency, "CHF", true)], []);

        DraftContentText.Of(new Draft(), new DraftFields { Sheets = [sheet] }).ShouldBe("Empty\nAmount (CHF)");
    }

    [Test]
    public void An_amount_with_more_than_two_decimals_is_not_shortened()
    {
        var fields = new DraftFields { Currency = "CHF", Positions = [new("Page", 1000, "x", 0.0125m, 12.5m)] };

        DraftContentText.Of(new Draft(), fields).ShouldBe("1 | Page | 1000 x × 0.0125 | CHF 12.50\nΣ CHF 12.50");
    }
}

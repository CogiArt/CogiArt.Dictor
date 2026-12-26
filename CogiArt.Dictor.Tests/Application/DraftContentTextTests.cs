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

        foreach (var part in new[] { "3 x × 1200.5", "EUR 3601.5", "25 %", "77.35", "CHF", "Σ EUR 3601.5" })
        {
            shown.ShouldContain(part);
        }
    }
}

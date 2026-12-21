// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Services;
using Shouldly;

namespace CogiArt.Dictor.Tests.Application;

[TestFixture]
public class OfferAndFormatTests
{
    [TestCase(3, 1200, 3600.00)]
    [TestCase(1.5, 33.335, 50.00)]
    [TestCase(1, 0.005, 0.01)]
    [TestCase(7, 0.333, 2.33)]
    public void A_line_total_is_quantity_times_price_rounded_to_cents(decimal quantity, decimal unitPrice, decimal expected)
    {
        OfferCalculator.LineTotal(quantity, unitPrice).ShouldBe(expected);
    }

    [TestCase("de", "CH", 3600, "3'600.00")]
    [TestCase("de", "CH", 1234567.5, "1'234'567.50")]
    [TestCase("en", "GB", 3600, "3,600.00")]
    [TestCase("de", "CH", 0.5, "0.50")]
    public void Money_follows_language_and_country(string language, string country, decimal amount, string expected)
    {
        DocumentCultures.Money(amount, DocumentCultures.For(language, country)).ShouldBe(expected);
    }

    [Test]
    public void A_quantity_drops_needless_decimals()
    {
        var swiss = DocumentCultures.For("de", "CH");
        DocumentCultures.Quantity(3m, swiss).ShouldBe("3");
        DocumentCultures.Quantity(1.5m, swiss).ShouldBe("1.5");
    }

    [Test]
    public void Markdown_bytes_are_deterministic_with_lf_one_final_newline_and_no_bom()
    {
        var first = MarkdownFile.Bytes(MarkdownFile.Normalize("﻿# Titel\r\n\r\nText  \r\n\r\n\r\n"));
        var second = MarkdownFile.Bytes(MarkdownFile.Normalize("# Titel\n\nText"));

        first.ShouldBe(second);
        System.Text.Encoding.UTF8.GetString(first).ShouldBe("# Titel\n\nText\n");
        first[0].ShouldBe((byte)'#');
    }

    [TestCase("# Kündigung\n\nText", "Kündigung")]
    [TestCase("\n\n  Erste Zeile  \nZweite", "Erste Zeile")]
    [TestCase("", "")]
    public void The_title_is_the_first_non_empty_line(string text, string expected)
    {
        OrderTitle.From(text).ShouldBe(expected);
    }
}

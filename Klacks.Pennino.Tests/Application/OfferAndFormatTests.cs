// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Services;
using Shouldly;

namespace Klacks.Pennino.Tests.Application;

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

    [TestCase("de", 3600, "3'600.00")]
    [TestCase("de", 1234567.5, "1'234'567.50")]
    [TestCase("en", 3600, "3,600.00")]
    [TestCase("de", 0.5, "0.50")]
    public void Money_uses_the_swiss_or_english_format(string language, decimal amount, string expected)
    {
        DocumentLanguageFormats.Money(amount, language).ShouldBe(expected);
    }

    [Test]
    public void A_quantity_drops_needless_decimals()
    {
        DocumentLanguageFormats.Quantity(3m, "de").ShouldBe("3");
        DocumentLanguageFormats.Quantity(1.5m, "de").ShouldBe("1.5");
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

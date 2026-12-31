// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Tests.Architecture;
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

    [TestCase("", "Dear Sam")]
    [TestCase("Summarise this:\n", "Summarise this:")]
    public void The_title_of_pasted_text_is_its_first_real_line_never_the_marks_around_it(string before, string expected)
    {
        const string code = "0123456789abcdef";
        var text = $"{before}<<pasted-text {code}>>\n{PastedTextMarks.Notice}\n\nDear Sam\nSecond line\n<</pasted-text {code}>>\nThanks";

        OrderTitle.From(text).ShouldBe(expected);
        OrderTitle.From(text.ReplaceLineEndings("\r\n")).ShouldBe(expected);
    }

    [TestCase("What is <<pasted-text 0123456789abcdef>>?")]
    [TestCase("<<pasted-text abc>>")]
    public void A_line_that_only_looks_like_a_mark_stays_the_title(string text)
    {
        OrderTitle.From(text).ShouldBe(text);
    }

    [Test]
    public void The_screen_knows_the_same_notice_of_pasted_text()
    {
        var constants = File.ReadAllText(Path.Combine(RepositoryPaths.RepositoryRoot(), "CogiArt.Dictor.Ui", "src", "app", "domain", "constants", "pasted-text.constants.ts"));

        constants.Replace("\\'", "'").ShouldContain($"'{PastedTextMarks.Notice}'");
    }
}

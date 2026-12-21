// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Documents;
using CogiArt.Dictor.Api.Infrastructure.Documents;
using Shouldly;

namespace CogiArt.Dictor.Tests.Documents;

[TestFixture]
public class MarkdownInlineParserTests
{
    [Test]
    public void Plain_text_is_one_unformatted_run()
    {
        MarkdownInlineParser.Parse("Hello world").ShouldBe([new InlineRun("Hello world")]);
    }

    [TestCase("a **b** c", InlineStyle.Bold)]
    [TestCase("a *b* c", InlineStyle.Italic)]
    [TestCase("a __b__ c", InlineStyle.Underline)]
    public void A_marked_span_gets_its_style_and_keeps_the_blanks_around_it(string text, InlineStyle style)
    {
        MarkdownInlineParser.Parse(text).ShouldBe([new InlineRun("a "), new InlineRun("b", style), new InlineRun(" c")]);
    }

    [Test]
    public void Styles_nest()
    {
        MarkdownInlineParser.Parse("**bold *both* __all *three*__**").ShouldBe(
        [
            new InlineRun("bold ", InlineStyle.Bold),
            new InlineRun("both", InlineStyle.Bold | InlineStyle.Italic),
            new InlineRun(" ", InlineStyle.Bold),
            new InlineRun("all ", InlineStyle.Bold | InlineStyle.Underline),
            new InlineRun("three", InlineStyle.Bold | InlineStyle.Underline | InlineStyle.Italic),
        ]);
    }

    [Test]
    public void Italic_around_bold_closes_at_the_last_marker()
    {
        MarkdownInlineParser.Parse("*a **b** c*").ShouldBe(
        [
            new InlineRun("a ", InlineStyle.Italic),
            new InlineRun("b", InlineStyle.Italic | InlineStyle.Bold),
            new InlineRun(" c", InlineStyle.Italic),
        ]);
    }

    [Test]
    public void Three_stars_give_bold_italic()
    {
        MarkdownInlineParser.Parse("***both***").ShouldBe([new InlineRun("both", InlineStyle.Bold | InlineStyle.Italic)]);
    }

    [TestCase("an **unclosed bold")]
    [TestCase("an *unclosed italic")]
    [TestCase("an __unclosed underline")]
    [TestCase("5 * 3 * 2")]
    [TestCase("a ** b ** c")]
    [TestCase("****")]
    [TestCase("snake_case_name")]
    public void Markers_without_a_partner_stay_literal(string text)
    {
        MarkdownInlineParser.Parse(text).ShouldBe([new InlineRun(text)]);
    }

    [Test]
    public void A_backslash_keeps_a_marker_literal()
    {
        MarkdownInlineParser.Parse("\\*not italic\\* and \\_\\_x").ShouldBe([new InlineRun("*not italic* and __x")]);
    }

    [Test]
    public void A_backslash_before_another_character_stays()
    {
        MarkdownInlineParser.Parse("C:\\Temp").ShouldBe([new InlineRun("C:\\Temp")]);
    }

    [Test]
    public void Empty_text_gives_no_runs()
    {
        MarkdownInlineParser.Parse(string.Empty).ShouldBeEmpty();
    }

    [TestCase("** a ")]
    [TestCase("**a ")]
    [TestCase("*a ")]
    [TestCase("__a ")]
    [TestCase("*a **b ")]
    public void A_long_line_of_unmatched_markers_is_parsed_fast(string piece)
    {
        var text = string.Concat(Enumerable.Repeat(piece, 40000 / piece.Length));
        var watch = System.Diagnostics.Stopwatch.StartNew();

        var runs = MarkdownInlineParser.Parse(text);

        watch.ElapsedMilliseconds.ShouldBeLessThan(500);
        string.Concat(runs.Select(run => run.Text)).Length.ShouldBeGreaterThan(0);
    }
}

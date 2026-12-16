// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Documents;
using Klacks.Pennino.Api.Infrastructure.Documents;
using Shouldly;

namespace Klacks.Pennino.Tests.Documents;

[TestFixture]
public class MarkdownBlockParserTests
{
    private readonly MarkdownBlockParser _parser = new();

    [TestCase("")]
    [TestCase("   \n\n  \r\n")]
    public void Empty_or_blank_input_gives_no_blocks(string text)
    {
        _parser.Parse(text).ShouldBeEmpty();
    }

    [Test]
    public void Null_input_gives_no_blocks()
    {
        _parser.Parse(null!).ShouldBeEmpty();
    }

    [TestCase("# One", 1, "One")]
    [TestCase("## Two", 2, "Two")]
    [TestCase("### Three  ", 3, "Three")]
    public void A_heading_line_gives_a_heading_of_its_level(string line, int level, string text)
    {
        var heading = _parser.Parse(line).ShouldHaveSingleItem().ShouldBeOfType<HeadingBlock>();

        heading.Level.ShouldBe(level);
        Text(heading.Runs).ShouldBe(text);
    }

    [TestCase("#### Four")]
    [TestCase("#NoBlank")]
    [TestCase("#")]
    public void A_line_that_is_no_heading_of_the_dialect_stays_text(string line)
    {
        var paragraph = _parser.Parse(line).ShouldHaveSingleItem().ShouldBeOfType<ParagraphBlock>();

        Text(paragraph.Runs).ShouldBe(line);
    }

    [Test]
    public void Lines_of_one_paragraph_are_joined_and_blank_lines_separate_paragraphs()
    {
        var blocks = _parser.Parse("first line\nsecond line\r\n\r\nnext paragraph");

        blocks.Count.ShouldBe(2);
        Text(blocks[0].ShouldBeOfType<ParagraphBlock>().Runs).ShouldBe("first line second line");
        Text(blocks[1].ShouldBeOfType<ParagraphBlock>().Runs).ShouldBe("next paragraph");
    }

    [Test]
    public void Bullet_items_form_one_bullet_list()
    {
        var list = _parser.Parse("- one\n- **two**\n- three").ShouldHaveSingleItem().ShouldBeOfType<ListBlock>();

        list.Kind.ShouldBe(ListKind.Bullet);
        list.Items.Select(item => Text(item.Runs)).ShouldBe(["one", "two", "three"]);
        list.Items[1].Runs.ShouldHaveSingleItem().Style.ShouldBe(InlineStyle.Bold);
    }

    [Test]
    public void Numbered_items_form_one_numbered_list_whatever_the_numbers()
    {
        var list = _parser.Parse("1. one\n1. two\n7. three").ShouldHaveSingleItem().ShouldBeOfType<ListBlock>();

        list.Kind.ShouldBe(ListKind.Numbered);
        list.Items.Count.ShouldBe(3);
    }

    [Test]
    public void A_change_of_list_kind_starts_a_new_list_and_a_blank_line_ends_a_list()
    {
        var blocks = _parser.Parse("- a\n1. b\n\n1. c");

        blocks.Select(block => block.ShouldBeOfType<ListBlock>().Kind).ShouldBe([ListKind.Bullet, ListKind.Numbered, ListKind.Numbered]);
    }

    [Test]
    public void A_wrapped_date_inside_a_paragraph_stays_paragraph_text()
    {
        var paragraph = _parser.Parse("Die Frist läuft bis zum\n31. Dezember 2026.").ShouldHaveSingleItem().ShouldBeOfType<ParagraphBlock>();

        Text(paragraph.Runs).ShouldBe("Die Frist läuft bis zum 31. Dezember 2026.");
    }

    [Test]
    public void A_numbered_list_keeps_the_number_of_its_first_item()
    {
        var list = _parser.Parse("3. third\n4. fourth").ShouldHaveSingleItem().ShouldBeOfType<ListBlock>();

        list.Start.ShouldBe(3);
        _parser.Parse("- a").ShouldHaveSingleItem().ShouldBeOfType<ListBlock>().Start.ShouldBe(1);
    }

    [Test]
    public void A_paragraph_that_starts_with_a_date_keeps_the_day_as_list_start_or_escapes_it()
    {
        _parser.Parse("16. Dezember 2026 war ein Mittwoch.").ShouldHaveSingleItem().ShouldBeOfType<ListBlock>().Start.ShouldBe(16);

        var escaped = _parser.Parse("16\\. Dezember 2026 war ein Mittwoch.").ShouldHaveSingleItem().ShouldBeOfType<ParagraphBlock>();
        Text(escaped.Runs).ShouldBe("16. Dezember 2026 war ein Mittwoch.");
    }

    [Test]
    public void A_line_right_after_a_list_item_continues_the_item()
    {
        var list = _parser.Parse("- first\n  continued\n- second").ShouldHaveSingleItem().ShouldBeOfType<ListBlock>();

        list.Items.Select(item => Text(item.Runs)).ShouldBe(["first continued", "second"]);
    }

    [Test]
    public void A_list_item_ends_an_open_paragraph()
    {
        var blocks = _parser.Parse("intro\n- item");

        blocks[0].ShouldBeOfType<ParagraphBlock>();
        blocks[1].ShouldBeOfType<ListBlock>();
    }

    [TestCase("-no blank")]
    [TestCase("1.no blank")]
    [TestCase("- ")]
    [TestCase("12 apples")]
    public void A_line_that_is_no_list_item_of_the_dialect_stays_text(string line)
    {
        _parser.Parse(line).ShouldHaveSingleItem().ShouldBeOfType<ParagraphBlock>();
    }

    [Test]
    public void A_pipe_table_gives_a_header_and_rows()
    {
        var table = _parser.Parse("| A | **B** |\n|---|:--:|\n| 1 | 2 |\n| 3 | 4 |").ShouldHaveSingleItem().ShouldBeOfType<TableBlock>();

        table.Header.Cells.Select(Text).ShouldBe(["A", "B"]);
        table.Header.Cells[1].ShouldHaveSingleItem().Style.ShouldBe(InlineStyle.Bold);
        table.Rows.Select(row => row.Cells.Select(Text).ToList()).ShouldBe([["1", "2"], ["3", "4"]]);
    }

    [Test]
    public void Missing_cells_are_added_empty_and_extra_cells_are_dropped()
    {
        var table = _parser.Parse("| A | B | C |\n|---|---|---|\n| 1 |\n| 1 | 2 | 3 | 4 |").ShouldHaveSingleItem().ShouldBeOfType<TableBlock>();

        table.Rows[0].Cells.Count.ShouldBe(3);
        table.Rows[0].Cells[1].ShouldBeEmpty();
        table.Rows[1].Cells.Select(Text).ShouldBe(["1", "2", "3"]);
    }

    [Test]
    public void An_escaped_pipe_stays_in_its_cell()
    {
        var table = _parser.Parse("| A \\| B | C |\n|---|---|").ShouldHaveSingleItem().ShouldBeOfType<TableBlock>();

        table.Header.Cells.Select(Text).ShouldBe(["A | B", "C"]);
        table.Rows.ShouldBeEmpty();
    }

    [Test]
    public void Pipe_lines_without_a_rule_line_stay_text()
    {
        _parser.Parse("| A | B |\n| 1 | 2 |").ShouldHaveSingleItem().ShouldBeOfType<ParagraphBlock>();
    }

    [Test]
    public void A_line_after_a_table_starts_a_new_paragraph()
    {
        var blocks = _parser.Parse("| A |\n|---|\n| 1 |\nafter");

        blocks[0].ShouldBeOfType<TableBlock>().Rows.Count.ShouldBe(1);
        blocks[1].ShouldBeOfType<ParagraphBlock>();
    }

    [Test]
    public void The_page_break_line_gives_a_page_break_between_paragraphs()
    {
        var blocks = _parser.Parse("before\n---pagebreak---\nafter");

        blocks.Select(block => block.GetType()).ShouldBe([typeof(ParagraphBlock), typeof(PageBreakBlock), typeof(ParagraphBlock)]);
    }

    [Test]
    public void The_sample_body_gives_every_kind_of_block()
    {
        var blocks = _parser.Parse(SampleLetters.Body);

        blocks.OfType<HeadingBlock>().Select(heading => heading.Level).ShouldBe([1, 2, 3, 2]);
        blocks.OfType<ListBlock>().Select(list => list.Kind).ShouldBe([ListKind.Bullet, ListKind.Numbered, ListKind.Numbered]);
        blocks.OfType<TableBlock>().ShouldHaveSingleItem().Rows.Count.ShouldBe(2);
        blocks.OfType<PageBreakBlock>().Count().ShouldBe(1);
    }

    private static string Text(IReadOnlyList<InlineRun> runs) => string.Concat(runs.Select(run => run.Text));
}

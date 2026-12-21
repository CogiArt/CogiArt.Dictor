// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.IO.Compression;
using System.Text;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models;
using CogiArt.Dictor.Api.Domain.Models.Documents;
using CogiArt.Dictor.Api.Domain.Models.Orders;
using CogiArt.Dictor.Api.Infrastructure.Documents;
using CogiArt.Dictor.Tests.Documents;
using Shouldly;

namespace CogiArt.Dictor.Tests.Application;

/// <summary>
/// The plan of a draft with filled-in placeholders: which values are taken, how they are escaped for the Markdown dialect of a Word
/// body, which limits still hold, and that the rendered Word, Excel and PowerPoint documents carry the values and no placeholder.
/// </summary>
[TestFixture]
public class PlaceholderFillTests
{
    private const string Language = "de";

    [Test]
    public void Values_replace_every_occurrence_in_fields_and_body_and_the_rest_of_the_draft_stays()
    {
        var draft = Letter(
            new DraftFields { Subject = "Brief an NAME-0001", Recipient = "NAME-0001\nMAIL-0001", Salutation = "Liebe NAME-0001-1", Language = Language },
            "Hallo NAME-0001-1, NAME-0001s Termin. TEL-0001 bleibt offen.");

        var plan = PlaceholderFill.Plan(draft, Typed(("NAME-0001", " Anna Muster "), ("NAME-0001-1", "Anna"), ("MAIL-0001", "anna@example.ch")), Language)!;

        plan.Fields.Subject.ShouldBe("Brief an Anna Muster");
        plan.Fields.Recipient.ShouldBe("Anna Muster\nanna@example.ch");
        plan.Fields.Salutation.ShouldBe("Liebe Anna");
        plan.Body.ShouldBe("Hallo Anna, Anna Musters Termin. TEL-0001 bleibt offen.");
        plan.TemplateKey.ShouldBe("letter");
        plan.Language.ShouldBe(Language);
        plan.ComposedBy.ShouldBe(ComposerKind.Model);
        DraftPlaceholders.Find(plan.Fields.Subject!, plan.Fields, plan.Body).ShouldBe(["TEL-0001"]);
    }

    [TestCase("Ann\nMuster")]
    [TestCase("Ann\rMuster")]
    [TestCase("Ann\tMuster")]
    [TestCase("Ann\u2028Muster")]
    [TestCase("Anna\u202EMuster")]
    [TestCase("Anna\u200BMuster")]
    [TestCase("Anna\U000E0041")]
    [TestCase("   ")]
    [TestCase("")]
    [TestCase("NAME-0002")]
    [TestCase("Herr MAIL-0009")]
    public void An_unacceptable_value_refuses_the_whole_fill(string value) =>
        PlaceholderFill.Plan(Letter(new DraftFields(), "NAME-0001 und NAME-0002"), Typed(("NAME-0001", value)), Language).ShouldBeNull();

    [Test]
    public void A_value_longer_than_the_limit_is_refused() =>
        PlaceholderFill.Plan(Letter(new DraftFields(), "NAME-0001"), Typed(("NAME-0001", new string('a', 201))), Language).ShouldBeNull();

    [TestCase("NAME-0003")]
    [TestCase("EMAIL-0001")]
    [TestCase("anything")]
    public void A_placeholder_that_is_not_open_in_the_draft_is_refused(string token) =>
        PlaceholderFill.Plan(Letter(new DraftFields(), "NAME-0001"), Typed((token, "Anna")), Language).ShouldBeNull();

    [Test]
    public void No_values_are_refused() =>
        PlaceholderFill.Plan(Letter(new DraftFields(), "NAME-0001"), Typed(), Language).ShouldBeNull();

    [Test]
    public void Filling_the_same_draft_again_after_a_fill_finds_nothing_open()
    {
        var draft = Letter(new DraftFields { Language = Language }, "NAME-0001");
        var plan = PlaceholderFill.Plan(draft, Typed(("NAME-0001", "Anna")), Language)!;
        draft.Body = plan.Body;

        PlaceholderFill.Plan(draft, Typed(("NAME-0001", "Anna")), Language).ShouldBeNull();
    }

    [Test]
    public void A_value_with_markdown_characters_stays_plain_text_in_a_word_body()
    {
        const string value = "**fett** _x_ | \\ Müller-Meier 3.5";
        var draft = Letter(new DraftFields { Language = Language }, "NAME-0001\n\n| A | B |\n|---|---|\n| NAME-0001 | c |\n\n- NAME-0002");

        var plan = PlaceholderFill.Plan(draft, Typed(("NAME-0001", value), ("NAME-0002", "# 1. - x")), Language)!;
        var blocks = new MarkdownBlockParser().Parse(plan.Body);

        blocks.Count.ShouldBe(3);
        Plain(((ParagraphBlock)blocks[0]).Runs).ShouldBe(value);
        var row = ((TableBlock)blocks[1]).Rows.Single();
        row.Cells.Count.ShouldBe(2);
        Plain(row.Cells[0]).ShouldBe(value);
        Plain(((ListBlock)blocks[2]).Items.Single().Runs).ShouldBe("# 1. - x");
    }

    [TestCase("# Titel")]
    [TestCase("- Punkt")]
    [TestCase("12. Dezember")]
    [TestCase("| a | b |")]
    public void A_value_at_the_start_of_a_line_never_becomes_a_heading_list_or_table(string value)
    {
        var plan = PlaceholderFill.Plan(Letter(new DraftFields { Language = Language }, "NAME-0001 Rest"), Typed(("NAME-0001", value)), Language)!;

        var block = new MarkdownBlockParser().Parse(plan.Body).Single().ShouldBeOfType<ParagraphBlock>();
        Plain(block.Runs).ShouldBe(value + " Rest");
    }

    [Test]
    public void A_markdown_file_takes_the_value_as_typed()
    {
        var draft = Letter(new DraftFields { Title = "Ticket NAME-0001", Language = Language }, "Von NAME-0001 *wichtig*");
        draft.TemplateKey = "markdown";
        draft.Format = DraftFormat.Markdown;

        var plan = PlaceholderFill.Plan(draft, Typed(("NAME-0001", "Anna_B")), Language)!;

        plan.Body.ShouldBe("Von Anna_B *wichtig*");
        plan.Fields.Title.ShouldBe("Ticket Anna_B");
    }

    [Test]
    public void A_sheet_name_that_breaks_the_excel_rules_after_the_fill_is_refused()
    {
        var draft = Sheet(new SheetPlan("NAME-0001", [new SheetColumn("Name", SheetColumnType.Text, null, false)], [[SheetCell.OfText("x")]]));

        PlaceholderFill.Plan(draft, Typed(("NAME-0001", "Anna/Ben")), Language).ShouldBeNull();
        PlaceholderFill.Plan(draft, Typed(("NAME-0001", new string('a', 32))), Language).ShouldBeNull();
        PlaceholderFill.Plan(draft, Typed(("NAME-0001", "Anna")), Language)!.Fields.Sheets!.Single().Name.ShouldBe("Anna");
    }

    [Test]
    public void A_slide_text_beyond_its_limit_after_the_fill_is_refused()
    {
        var draft = Deck(
            new SlidePlan(SlideLayout.Title, "Für NAME-0001", "Untertitel"),
            new SlidePlan(SlideLayout.Table, "Tabelle", Columns: ["Wer", "Was"], Rows: [["NAME-0001", "x"]]));

        PlaceholderFill.Plan(draft, Typed(("NAME-0001", new string('a', 41))), Language).ShouldBeNull();
        PlaceholderFill.Plan(draft, Typed(("NAME-0001", "Anna")), Language)!.Fields.Slides![1].Rows![0][0].ShouldBe("Anna");
    }

    [Test]
    public void A_rendered_workbook_holds_the_values_and_no_placeholder()
    {
        var draft = Sheet(new SheetPlan(
            "Liste REF-0001",
            [new SheetColumn("Name TEL-0001", SheetColumnType.Text, null, false), new SheetColumn("Tage", SheetColumnType.Number, null, true)],
            [[SheetCell.OfText("NAME-0001"), SheetCell.OfNumber(2)], [SheetCell.OfText("=NAME-0001"), null]]));

        var plan = PlaceholderFill.Plan(draft, Typed(("NAME-0001", "Anna"), ("TEL-0001", "+41 44 000 00 00"), ("REF-0001", "R7")), Language)!;
        var bytes = SampleSheets.Renderer().Render("Liste", plan.Fields.Sheets!, DocumentCultures.For(Language, "CH"));

        var xml = PackageText(bytes);
        DraftPlaceholders.Contains(xml).ShouldBeFalse();
        xml.ShouldContain("Anna");
        xml.ShouldContain("Liste R7");
    }

    [Test]
    public void A_rendered_deck_holds_the_values_and_no_placeholder()
    {
        var draft = Deck(
            new SlidePlan(SlideLayout.Title, "Für NAME-0001", "MAIL-0001", Notes: "Dank an NAME-0001-1"),
            new SlidePlan(SlideLayout.Bullets, "Punkte", Bullets: [new SlideBullet("NAME-0001s Idee", 0)]));

        var plan = PlaceholderFill.Plan(draft, Typed(("NAME-0001", "Anna Muster"), ("NAME-0001-1", "Anna"), ("MAIL-0001", "anna@example.ch")), Language)!;
        var bytes = SampleDecks.Renderer().Render("Deck", plan.Fields.Slides!, DocumentCultures.For(Language, "CH"));

        var xml = PackageText(bytes);
        DraftPlaceholders.Contains(xml).ShouldBeFalse();
        xml.ShouldContain("Anna Musters Idee");
        xml.ShouldContain("anna@example.ch");
    }

    [Test]
    public void A_rendered_letter_holds_the_values_and_no_placeholder()
    {
        var draft = Letter(
            new DraftFields { Subject = "Brief an NAME-0001", Recipient = "NAME-0001", Salutation = "Liebe NAME-0001-1", Closing = "Gruss", Language = Language },
            "Hallo **NAME-0001-1**, deine Mail MAIL-0001.");

        var plan = PlaceholderFill.Plan(draft, Typed(("NAME-0001", "Anna Muster"), ("NAME-0001-1", "Anna"), ("MAIL-0001", "anna_m@example.ch")), Language)!;
        var content = new WordContentBuilder(new MarkdownBlockParser()).Build(plan, new OwnerProfile { Language = Language });
        var bytes = SampleLetters.Renderer().Render(content);

        var xml = PackageText(bytes);
        DraftPlaceholders.Contains(xml).ShouldBeFalse();
        xml.ShouldContain("anna_m@example.ch");
        xml.ShouldContain("Brief an Anna Muster");
    }

    private static Draft Letter(DraftFields fields, string body) => new()
    {
        Id = Guid.NewGuid(),
        TemplateKey = "letter",
        Format = DraftFormat.Docx,
        ComposedBy = ComposerKind.Model,
        State = DraftState.AwaitingRelease,
        Subject = fields.Subject ?? fields.Title ?? string.Empty,
        FieldsJson = DraftFieldsJson.Write(fields),
        Body = body,
    };

    private static Draft Sheet(SheetPlan sheet) => new()
    {
        Id = Guid.NewGuid(),
        TemplateKey = "sheet",
        Format = DraftFormat.Xlsx,
        ComposedBy = ComposerKind.Model,
        State = DraftState.AwaitingRelease,
        Subject = "Liste",
        FieldsJson = DraftFieldsJson.Write(new DraftFields { Title = "Liste", Sheets = [sheet], Language = Language }),
    };

    private static Draft Deck(params SlidePlan[] slides) => new()
    {
        Id = Guid.NewGuid(),
        TemplateKey = "slides",
        Format = DraftFormat.Pptx,
        ComposedBy = ComposerKind.Model,
        State = DraftState.AwaitingRelease,
        Subject = "Deck",
        FieldsJson = DraftFieldsJson.Write(new DraftFields { Title = "Deck", Slides = slides, Language = Language }),
    };

    private static Dictionary<string, string> Typed(params (string Token, string Value)[] values) =>
        values.ToDictionary(pair => pair.Token, pair => pair.Value, StringComparer.Ordinal);

    private static string Plain(IEnumerable<InlineRun> runs) => string.Concat(runs.Select(run => run.Text));

    private static string PackageText(byte[] bytes)
    {
        using var archive = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        var text = new StringBuilder();
        foreach (var entry in archive.Entries.Where(entry => entry.FullName.EndsWith(".xml", StringComparison.Ordinal)))
        {
            using var reader = new StreamReader(entry.Open());
            text.Append(reader.ReadToEnd());
        }

        return text.ToString();
    }
}

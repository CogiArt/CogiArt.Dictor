// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.IO.Compression;
using System.Security.Cryptography;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Documents;
using CogiArt.Dictor.Api.Infrastructure.Documents;
using Shouldly;
using DomainListItem = CogiArt.Dictor.Api.Domain.Models.Documents.ListItem;
using DomainTableRow = CogiArt.Dictor.Api.Domain.Models.Documents.TableRow;

namespace CogiArt.Dictor.Tests.Documents;

[TestFixture]
public class WordLetterRendererTests
{
    private const string WordNamespace = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    [Test]
    public void The_full_sample_letter_passes_the_validator()
    {
        Should.NotThrow(() => new OpenXmlValidationGate().EnsureValid(SampleLetters.Renderer().Render(SampleLetters.FullParsed())));
    }

    [Test]
    public void The_same_letter_at_the_same_clock_time_gives_identical_bytes()
    {
        var first = SampleLetters.Renderer().Render(SampleLetters.FullParsed());
        Thread.Sleep(TimeSpan.FromSeconds(2.1));
        var second = SampleLetters.Renderer().Render(SampleLetters.FullParsed());

        EntryNames(second).ShouldBe(EntryNames(first));
        foreach (var name in EntryNames(first))
        {
            EntryBytes(second, name).ShouldBe(EntryBytes(first, name), name);
        }

        SHA256.HashData(second).ShouldBe(SHA256.HashData(first));
    }

    [Test]
    public void Every_zip_entry_has_the_fixed_timestamp()
    {
        using var archive = new ZipArchive(new MemoryStream(SampleLetters.Renderer().Render(SampleLetters.FullParsed())), ZipArchiveMode.Read);

        archive.Entries.ShouldAllBe(entry => entry.LastWriteTime.DateTime == DeterministicZip.EntryTimestamp.DateTime);
        archive.Entries.Select(entry => entry.FullName).ShouldContain("docProps/core.xml");
    }

    [Test]
    public void The_core_properties_carry_the_clock_time_and_the_subject()
    {
        using var document = Open(SampleLetters.Renderer().Render(SampleLetters.FullParsed()));

        var properties = document.PackageProperties;
        properties.Created!.Value.ToUniversalTime().ShouldBe(SampleLetters.FixedUtcNow.UtcDateTime);
        properties.Modified!.Value.ToUniversalTime().ShouldBe(SampleLetters.FixedUtcNow.UtcDateTime);
        properties.Title.ShouldBe("Angebot Gartenpflege 2027");
        properties.Creator.ShouldBeNull();
    }

    [Test]
    public void Another_clock_time_changes_only_the_core_properties()
    {
        var first = SampleLetters.Renderer().Render(SampleLetters.FullParsed());
        var later = SampleLetters.Renderer(utcNow: SampleLetters.FixedUtcNow.AddMinutes(5)).Render(SampleLetters.FullParsed());

        EntryBytes(later, "word/document.xml").ShouldBe(EntryBytes(first, "word/document.xml"));
        EntryBytes(later, "docProps/core.xml").ShouldNotBe(EntryBytes(first, "docProps/core.xml"));
    }

    [Test]
    public void Bold_italic_and_underline_runs_carry_their_properties_and_keep_blanks()
    {
        var body = RenderBody(new ParagraphBlock(
        [
            new InlineRun("plain "),
            new InlineRun("bold", InlineStyle.Bold),
            new InlineRun(" "),
            new InlineRun("italic", InlineStyle.Italic),
            new InlineRun("under", InlineStyle.Underline),
        ]));

        var runs = body.Descendants<Run>().ToList();
        Run(runs, "bold").RunProperties!.Bold.ShouldNotBeNull();
        Run(runs, "italic").RunProperties!.Italic.ShouldNotBeNull();
        Run(runs, "under").RunProperties!.Underline!.Val!.Value.ShouldBe(UnderlineValues.Single);
        Run(runs, "plain ").RunProperties.ShouldBeNull();
        Run(runs, "plain ").GetFirstChild<Text>()!.Space!.Value.ShouldBe(DocumentFormat.OpenXml.SpaceProcessingModeValues.Preserve);
        BodyParagraphs(body).Single().InnerText.ShouldBe("plain bold italicunder");
    }

    [TestCase(1, "Heading1")]
    [TestCase(2, "Heading2")]
    [TestCase(3, "Heading3")]
    public void Headings_use_the_heading_styles(int level, string styleId)
    {
        var body = RenderBody(new HeadingBlock(level, [new InlineRun("Title text")]));

        BodyParagraphs(body).Single().ParagraphProperties!.ParagraphStyleId!.Val!.Value.ShouldBe(styleId);
    }

    [Test]
    public void The_last_item_of_a_list_is_followed_by_the_space_of_a_paragraph()
    {
        using var document = Open(Render(
            new ListBlock(ListKind.Bullet, [Item("a"), Item("b")]),
            new ParagraphBlock([new InlineRun("after")])));

        var paragraphs = BodyParagraphs(document.MainDocumentPart!.Document.Body!).ToList();

        paragraphs[0].ParagraphProperties!.SpacingBetweenLines.ShouldBeNull();
        paragraphs[1].ParagraphProperties!.SpacingBetweenLines!.After!.Value.ShouldBe("160");
    }

    [Test]
    public void List_items_carry_numbering_and_each_numbered_list_restarts()
    {
        var bytes = Render(
            new ListBlock(ListKind.Bullet, [Item("a"), Item("b")]),
            new ListBlock(ListKind.Numbered, [Item("one"), Item("two")]),
            new ListBlock(ListKind.Numbered, [Item("again")]));
        using var document = Open(bytes);
        var paragraphs = BodyParagraphs(document.MainDocumentPart!.Document.Body!).ToList();

        paragraphs.ShouldAllBe(paragraph => paragraph.ParagraphProperties!.NumberingProperties != null);
        var ids = paragraphs.Select(paragraph => paragraph.ParagraphProperties!.NumberingProperties!.NumberingId!.Val!.Value).ToList();
        ids[0].ShouldBe(ids[1]);
        ids[2].ShouldBe(ids[3]);
        ids[4].ShouldNotBe(ids[2]);
        paragraphs[0].ParagraphProperties!.ParagraphStyleId!.Val!.Value.ShouldBe("ListBullet");
        paragraphs[2].ParagraphProperties!.ParagraphStyleId!.Val!.Value.ShouldBe("ListNumber");

        var numbering = document.MainDocumentPart.NumberingDefinitionsPart!.Numbering;
        var restart = numbering.Elements<NumberingInstance>().Single(instance => instance.NumberID!.Value == ids[4]);
        restart.GetFirstChild<LevelOverride>()!.StartOverrideNumberingValue!.Val!.Value.ShouldBe(1);
        numbering.Elements<AbstractNum>()
            .Select(abstractNum => abstractNum.GetFirstChild<Level>()!.NumberingFormat!.Val!.Value)
            .ShouldBe([NumberFormatValues.Bullet, NumberFormatValues.Decimal]);
    }

    [Test]
    public void A_numbered_list_starts_at_its_first_number()
    {
        using var document = Open(Render(new ListBlock(ListKind.Numbered, [Item("third")], Start: 3)));
        var id = BodyParagraphs(document.MainDocumentPart!.Document.Body!).Single().ParagraphProperties!.NumberingProperties!.NumberingId!.Val!.Value;

        document.MainDocumentPart.NumberingDefinitionsPart!.Numbering.Elements<NumberingInstance>()
            .Single(instance => instance.NumberID!.Value == id)
            .GetFirstChild<LevelOverride>()!.StartOverrideNumberingValue!.Val!.Value.ShouldBe(3);
    }

    [Test]
    public void A_table_has_a_grid_a_bold_repeated_header_row_and_its_rows()
    {
        var body = RenderBody(new TableBlock(
            new DomainTableRow([[new InlineRun("H1")], [new InlineRun("H2")]]),
            [new DomainTableRow([[new InlineRun("a")], []])]));

        var table = body.Descendants<Table>().Single();
        table.GetFirstChild<TableProperties>()!.TableStyle!.Val!.Value.ShouldBe("TableGrid");
        table.GetFirstChild<TableGrid>()!.Elements<GridColumn>().Count().ShouldBe(2);
        var rows = table.Elements<DocumentFormat.OpenXml.Wordprocessing.TableRow>().ToList();
        rows.Count.ShouldBe(2);
        rows[0].TableRowProperties!.GetFirstChild<TableHeader>().ShouldNotBeNull();
        rows[0].Descendants<Run>().ShouldAllBe(run => run.RunProperties!.Bold != null);
        rows[1].Elements<TableCell>().Count().ShouldBe(2);
        rows[1].Elements<TableCell>().ShouldAllBe(cell => cell.Elements<Paragraph>().Any());
    }

    [Test]
    public void A_page_break_is_a_run_break_of_type_page()
    {
        var body = RenderBody(new PageBreakBlock());

        body.Descendants<Break>().Single().Type!.Value.ShouldBe(BreakValues.Page);
    }

    [Test]
    public void The_letter_fields_are_tagged_content_controls_in_letter_order()
    {
        using var document = Open(SampleLetters.Renderer().Render(SampleLetters.FullParsed()));
        var fields = document.MainDocumentPart!.Document.Body!.Elements<SdtBlock>()
            .ToDictionary(field => field.SdtProperties!.GetFirstChild<Tag>()!.Val!.Value!, field => field);

        fields.Keys.ShouldBe(["sender", "recipient", "date", "subject", "salutation", "body", "closing", "signature"]);
        Lines(fields["sender"]).ShouldBe(["Muster Gartenbau", "Bahnhofstrasse 1", "8001 Zürich"]);
        Lines(fields["recipient"]).ShouldBe(["Frau", "Anna Beispiel", "Seeweg 12", "8800 Thalwil"]);
        Lines(fields["date"]).ShouldBe(["Zürich, 16. Dezember 2026"]);
        Lines(fields["subject"]).ShouldBe(["Angebot Gartenpflege 2027"]);
        Lines(fields["salutation"]).ShouldBe(["Sehr geehrte Frau Beispiel"]);
        Lines(fields["closing"]).ShouldBe(["Freundliche Grüsse"]);
        Lines(fields["signature"]).ShouldBe(["Hans Muster"]);
        fields["body"].Descendants<Table>().ShouldHaveSingleItem();
    }

    [Test]
    public void The_sender_is_right_aligned_and_the_subject_uses_the_title_style()
    {
        using var document = Open(SampleLetters.Renderer().Render(SampleLetters.FullParsed()));
        var fields = document.MainDocumentPart!.Document.Body!.Elements<SdtBlock>().ToList();

        fields[0].Descendants<Paragraph>().ShouldAllBe(paragraph => paragraph.ParagraphProperties!.Justification!.Val!.Value == JustificationValues.Right);
        fields[3].Descendants<Paragraph>().Single().ParagraphProperties!.ParagraphStyleId!.Val!.Value.ShouldBe("Title");
    }

    [Test]
    public void The_date_line_uses_the_local_date_not_the_utc_date()
    {
        var lateEvening = new DateTimeOffset(2026, 12, 15, 23, 30, 0, TimeSpan.Zero);
        using var document = Open(SampleLetters.Renderer(utcNow: lateEvening).Render(SampleLetters.FullParsed()));

        Lines(Field(document, "date")).ShouldBe(["Zürich, 16. Dezember 2026"]);
    }

    [Test]
    public void Without_a_place_the_date_line_is_the_date_only()
    {
        using var document = Open(SampleLetters.Renderer(place: " ").Render(SampleLetters.FullParsed()));

        Lines(Field(document, "date")).ShouldBe(["16. Dezember 2026"]);
    }

    [Test]
    public void Empty_fields_are_left_out_and_the_letter_stays_valid()
    {
        using var document = Open(SampleLetters.Renderer().Render(new LetterContent()));

        document.MainDocumentPart!.Document.Body!.Elements<SdtBlock>()
            .Select(field => field.SdtProperties!.GetFirstChild<Tag>()!.Val!.Value)
            .ShouldBe(["date"]);
    }

    [Test]
    public void Control_characters_from_pasted_text_are_removed()
    {
        var letter = SampleLetters.FullParsed() with
        {
            Subject = "Bad\u0001subject",
            Body = [new ParagraphBlock([new InlineRun("x\u0007y😀")])],
        };
        using var document = Open(SampleLetters.Renderer().Render(letter));

        Lines(Field(document, "subject")).ShouldBe(["Badsubject"]);
        Lines(Field(document, "body")).ShouldBe(["xy😀"]);
    }

    [Test]
    public void The_page_is_a4_with_margins_of_two_and_a_half_centimetres_and_the_styles_are_named()
    {
        using var document = Open(SampleLetters.Renderer().Render(SampleLetters.FullParsed()));
        var section = document.MainDocumentPart!.Document.Body!.GetFirstChild<SectionProperties>()!;

        section.GetFirstChild<PageSize>()!.Width!.Value.ShouldBe(11906u);
        section.GetFirstChild<PageSize>()!.Height!.Value.ShouldBe(16838u);
        section.GetFirstChild<PageMargin>()!.Top!.Value.ShouldBe(1417);
        section.GetFirstChild<PageMargin>()!.Left!.Value.ShouldBe(1417u);
        document.MainDocumentPart.StyleDefinitionsPart!.Styles!.Elements<Style>()
            .Select(style => style.StyleId!.Value)
            .ShouldBe(["Normal", "Title", "Heading1", "Heading2", "Heading3", "ListBullet", "ListNumber", "Address", "TableGrid"]);
    }

    [Test]
    public void The_body_xml_uses_the_word_namespace_for_the_formatting_elements()
    {
        var xml = System.Text.Encoding.UTF8.GetString(EntryBytes(SampleLetters.Renderer().Render(SampleLetters.FullParsed()), "word/document.xml"));

        xml.ShouldContain($"xmlns:w=\"{WordNamespace}\"");
        xml.ShouldContain("<w:b />");
        xml.ShouldContain("<w:i />");
        xml.ShouldContain("<w:u w:val=\"single\" />");
        xml.ShouldContain("<w:numPr>");
        xml.ShouldContain("<w:tbl>");
        xml.ShouldContain("<w:br w:type=\"page\" />");
    }

    private static byte[] Render(params DocumentBlock[] blocks) =>
        SampleLetters.Renderer().Render(new LetterContent { Body = blocks });

    private static Body RenderBody(params DocumentBlock[] blocks)
    {
        using var document = Open(Render(blocks));
        return (Body)document.MainDocumentPart!.Document.Body!.CloneNode(true);
    }

    private static IEnumerable<Paragraph> BodyParagraphs(Body body) =>
        body.Elements<SdtBlock>()
            .Single(field => field.SdtProperties!.GetFirstChild<Tag>()!.Val!.Value == "body")
            .Descendants<Paragraph>()
            .Where(paragraph => paragraph.Ancestors<Table>().FirstOrDefault() is null);

    private static SdtBlock Field(WordprocessingDocument document, string tag) =>
        document.MainDocumentPart!.Document.Body!.Elements<SdtBlock>()
            .Single(field => field.SdtProperties!.GetFirstChild<Tag>()!.Val!.Value == tag);

    private static List<string> Lines(SdtBlock field) => field.Descendants<Paragraph>().Select(paragraph => paragraph.InnerText).ToList();

    private static Run Run(IEnumerable<Run> runs, string text) => runs.Single(run => run.InnerText == text);

    private static DomainListItem Item(string text) => new([new InlineRun(text)]);

    private static WordprocessingDocument Open(byte[] bytes) => WordprocessingDocument.Open(new MemoryStream(bytes), false);

    private static List<string> EntryNames(byte[] package)
    {
        using var archive = new ZipArchive(new MemoryStream(package), ZipArchiveMode.Read);
        return archive.Entries.Select(entry => entry.FullName).ToList();
    }

    private static byte[] EntryBytes(byte[] package, string entryName)
    {
        using var archive = new ZipArchive(new MemoryStream(package), ZipArchiveMode.Read);
        using var stream = archive.GetEntry(entryName)!.Open();
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
}

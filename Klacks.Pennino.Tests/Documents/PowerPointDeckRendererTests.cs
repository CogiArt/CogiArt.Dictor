// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.IO.Compression;
using System.Security.Cryptography;
using System.Xml;
using DocumentFormat.OpenXml.Packaging;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Exceptions;
using Klacks.Pennino.Api.Infrastructure.Documents;
using Klacks.Pennino.Api.Application.Services;
using Shouldly;
using A = DocumentFormat.OpenXml.Drawing;
using P = DocumentFormat.OpenXml.Presentation;

namespace Klacks.Pennino.Tests.Documents;

/// <summary>
/// The PowerPoint deck: valid Open XML (Office 2019 rules), one slide per plan on its layout, titles, subtitles, bullets with levels,
/// two columns, the table with explicit cell formatting and no table style, notes pages only for slides with notes, the slide number
/// field, the font step for a short and a worst-case slide, identical bytes for identical input, a package without links, actions,
/// external relationships, media, embedded objects or macros, text without XML-illegal characters, and readable theme colours.
/// </summary>
[TestFixture]
public class PowerPointDeckRendererTests
{
    private const string PresentationMainContentType = "application/vnd.openxmlformats-officedocument.presentationml.presentation.main+xml";

    private static readonly string[] ForbiddenElements =
    [
        "hlinkClick", "hlinkHover", "hlinkMouseOver", "oleObj", "control", "custData", "custDataLst", "snd", "sndTgt", "blip",
        "videoFile", "audioFile", "wavAudioFile", "quickTimeFile", "audioCd", "embed",
    ];

    private static readonly string[] AllowedContentTypes =
    [
        "application/xml",
        "application/vnd.openxmlformats-package.relationships+xml",
        PresentationMainContentType,
        "application/vnd.openxmlformats-officedocument.presentationml.slideMaster+xml",
        "application/vnd.openxmlformats-officedocument.presentationml.slideLayout+xml",
        "application/vnd.openxmlformats-officedocument.presentationml.slide+xml",
        "application/vnd.openxmlformats-officedocument.presentationml.notesMaster+xml",
        "application/vnd.openxmlformats-officedocument.presentationml.notesSlide+xml",
        "application/vnd.openxmlformats-officedocument.presentationml.presProps+xml",
        "application/vnd.openxmlformats-officedocument.presentationml.viewProps+xml",
        "application/vnd.openxmlformats-officedocument.presentationml.tableStyles+xml",
        "application/vnd.openxmlformats-officedocument.theme+xml",
        "application/vnd.openxmlformats-package.core-properties+xml",
    ];

    [Test]
    public void A_title_slide_deck_passes_the_validator()
    {
        var bytes = SampleDecks.Renderer().Render("Ergebnisse Q4 2026", SampleDecks.TitleOnly(), DocumentCultures.For("de", "CH"));

        Should.NotThrow(() => new OpenXmlValidationGate().EnsureValidPresentation(bytes));
    }

    [Test]
    public void A_damaged_deck_is_refused_by_the_gate()
    {
        var bytes = SampleDecks.Renderer().Render("Ergebnisse Q4 2026", SampleDecks.TitleOnly(), DocumentCultures.For("de", "CH"));
        using var stream = new MemoryStream();
        stream.Write(bytes);
        using (var document = PresentationDocument.Open(stream, isEditable: true))
        {
            document.PresentationPart!.Presentation.InsertAt(new P.SlideSize { Cx = 1, Cy = 1 }, 0);
        }

        Should.Throw<DocumentValidationException>(() => new OpenXmlValidationGate().EnsureValidPresentation(stream.ToArray()));
    }

    [Test]
    public void The_ordinary_and_the_worst_case_deck_pass_the_validator()
    {
        Should.NotThrow(() => SampleDecks.Renderer().Render("Ergebnisse", SampleDecks.Ordinary(), DocumentCultures.For("de", "CH")));
        Should.NotThrow(() => SampleDecks.Renderer().Render("Grenzfall", SampleDecks.WorstCase(), DocumentCultures.For("en", "GB")));
    }

    [Test]
    public void The_same_slides_at_the_same_clock_time_give_identical_bytes()
    {
        SHA256.HashData(Ordinary()).ShouldBe(SHA256.HashData(Ordinary()));
    }

    [Test]
    public void The_deck_is_sixteen_by_nine_with_one_master_six_layouts_and_a_slide_per_plan_on_its_layout()
    {
        using var document = Open(Ordinary());
        var presentation = document.PresentationPart!;

        presentation.Presentation.SlideSize!.Cx!.Value.ShouldBe(12192000);
        presentation.Presentation.SlideSize.Cy!.Value.ShouldBe(6858000);
        presentation.SlideMasterParts.Count().ShouldBe(1);
        presentation.SlideMasterParts.Single().SlideLayoutParts.Count().ShouldBe(6);
        Slides(document).Select(slide => slide.SlideLayoutPart!.SlideLayout.CommonSlideData!.Name!.Value)
            .ShouldBe(["Title Slide", "Section Header", "Title and Content", "Two Content", "Title Only", "Closing"]);
        presentation.Presentation.SlideIdList!.Elements<P.SlideId>().Select(id => id.Id!.Value).ShouldBe([256U, 257U, 258U, 259U, 260U, 261U]);
        document.CoreFilePropertiesPart.ShouldNotBeNull();
    }

    [Test]
    public void Titles_subtitles_and_bullets_with_their_levels_are_in_order()
    {
        using var document = Open(Ordinary());
        var slides = Slides(document);

        Texts(slides[0]).ShouldBe(["Ergebnisse Q4 2026", "Team-Meeting, 12. Januar 2027"]);
        Placeholder(slides[0], P.PlaceholderValues.CenteredTitle).ShouldNotBeNull();
        Texts(slides[1]).ShouldBe(["Rückblick", "Was im vierten Quartal geschah"]);
        var body = Body(slides[2], 1);
        body.Elements<A.Paragraph>().Select(paragraph => paragraph.InnerText).ShouldBe(["Umsatz über Plan", "+8 % gegenüber Q3", "Zwei neue Kunden"]);
        body.Elements<A.Paragraph>().Select(paragraph => paragraph.ParagraphProperties?.Level?.Value ?? 0).ShouldBe([0, 1, 0]);
        body.BodyProperties!.GetFirstChild<A.NormalAutoFit>().ShouldNotBeNull();
        Texts(slides[5]).ShouldBe(["Danke", "Fragen?"]);
    }

    [Test]
    public void A_two_column_slide_has_the_left_and_the_right_column_with_bold_headings()
    {
        using var document = Open(Ordinary());
        var slide = Slides(document)[3];

        var left = Body(slide, 1).Elements<A.Paragraph>().ToList();
        var right = Body(slide, 2).Elements<A.Paragraph>().ToList();
        left.Select(paragraph => paragraph.InnerText).ShouldBe(["Vorher", "Manuelle Planung", "Listen in Excel"]);
        right.Select(paragraph => paragraph.InnerText).ShouldBe(["Nachher", "Automatische Vorschläge"]);
        left[0].Descendants<A.RunProperties>().Single().Bold!.Value.ShouldBeTrue();
        left[0].ParagraphProperties!.GetFirstChild<A.NoBullet>().ShouldNotBeNull();
    }

    [Test]
    public void A_table_slide_has_the_cell_texts_a_violet_bold_header_and_no_table_style()
    {
        using var document = Open(Ordinary());
        var table = Slides(document)[4].Slide.Descendants<A.Table>().Single();

        var rows = table.Elements<A.TableRow>().Select(row => row.Elements<A.TableCell>().Select(cell => cell.InnerText).ToList()).ToList();
        rows.ShouldBe([
            ["Monat", "Umsatz", "Kunden"],
            ["Oktober", "CHF 120'000", "41"],
            ["November", "CHF 131'500", string.Empty],
            ["Dezember", "CHF 140'200", "44"],
        ]);
        table.Descendants<A.TableStyleId>().ShouldBeEmpty();
        table.GetFirstChild<A.TableGrid>()!.Elements<A.GridColumn>().Sum(column => column.Width!.Value).ShouldBe(10972800);
        var header = table.Elements<A.TableRow>().First().Elements<A.TableCell>().First();
        header.TableCellProperties!.GetFirstChild<A.SolidFill>()!.RgbColorModelHex!.Val!.Value.ShouldBe(PowerPointTheme.Accent1);
        header.Descendants<A.RunProperties>().Single().Bold!.Value.ShouldBeTrue();
        var banded = table.Elements<A.TableRow>().ElementAt(2).Elements<A.TableCell>().First();
        banded.TableCellProperties!.GetFirstChild<A.SolidFill>()!.RgbColorModelHex!.Val!.Value.ShouldBe(PowerPointTheme.Light2);
    }

    [Test]
    public void Only_slides_with_notes_have_a_notes_page_with_one_paragraph_per_line()
    {
        using var document = Open(Ordinary());
        var slides = Slides(document);

        slides.Select(slide => slide.NotesSlidePart is not null).ShouldBe([true, false, true, false, false, false]);
        var notes = slides[2].NotesSlidePart!.NotesSlide.Descendants<P.Shape>()
            .Single(shape => shape.Descendants<P.PlaceholderShape>().Single().Type?.Value == P.PlaceholderValues.Body);
        notes.TextBody!.Elements<A.Paragraph>().Select(paragraph => paragraph.InnerText).ShouldBe(["Zahlen aus dem Monatsbericht nennen.", "Dank an das Team."]);
        document.PresentationPart!.NotesMasterPart.ShouldNotBeNull();
        slides[2].NotesSlidePart!.NotesMasterPart.ShouldNotBeNull();
    }

    [Test]
    public void A_deck_without_notes_has_no_notes_master()
    {
        using var document = Open(SampleDecks.Renderer().Render("T", [new SlidePlan(SlideLayout.Title, "T")], DocumentCultures.For("de", "CH")));

        document.PresentationPart!.NotesMasterPart.ShouldBeNull();
        document.PresentationPart.Presentation.NotesMasterIdList.ShouldBeNull();
    }

    [Test]
    public void Content_slides_show_the_slide_number_field_and_cover_slides_do_not()
    {
        using var document = Open(Ordinary());
        var slides = Slides(document);

        slides.Select(slide => slide.Slide.Descendants<A.Field>().Count()).ShouldBe([0, 0, 1, 1, 1, 0]);
        slides[2].Slide.Descendants<A.Field>().Single().Type!.Value.ShouldBe("slidenum");
    }

    [Test]
    public void A_short_slide_gets_the_largest_font_step_and_the_worst_case_a_smaller_one_that_fits()
    {
        using var ordinary = Open(Ordinary());
        using var worst = Open(SampleDecks.Renderer().Render("Grenzfall", SampleDecks.WorstCase(), DocumentCultures.For("de", "CH")));

        Sizes(Body(Slides(ordinary)[2], 1)).ShouldBe([2400, 2000, 2400]);
        TitleSize(Slides(ordinary)[2]).ShouldBe(3200);
        TitleSize(Slides(ordinary)[0]).ShouldBe(4400);
        var worstBullets = Sizes(Body(Slides(worst)[2], 1)).Distinct().ToList();
        worstBullets.Max().ShouldBeLessThan(2400);
        worstBullets.Min().ShouldBeGreaterThanOrEqualTo(1200);
        Sizes(Body(Slides(worst)[3], 1)).Max().ShouldBeLessThan(2200);
        Slides(worst)[4].Slide.Descendants<A.Table>().Single().Descendants<A.RunProperties>().Select(run => run.FontSize!.Value).Distinct()
            .ShouldBe([1200]);
    }

    [Test]
    public void The_package_has_no_links_actions_external_targets_media_objects_or_macros()
    {
        var bytes = SampleDecks.Renderer().Render(
            "Grenzfall",
            [.. SampleDecks.WorstCase().Take(5), new SlidePlan(SlideLayout.Bullets, "Links", Bullets: [new SlideBullet("https://example.com and mailto:a@b.ch", 0)]), SampleDecks.WorstCase()[^1]],
            DocumentCultures.For("de", "CH"));
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);

        foreach (var entry in zip.Entries)
        {
            entry.FullName.ShouldNotContain("media", Case.Insensitive);
            entry.FullName.ShouldNotContain("embeddings", Case.Insensitive);
            entry.FullName.ShouldNotContain("vba", Case.Insensitive);
            entry.FullName.ShouldNotContain("customXml", Case.Insensitive);
            entry.FullName.ShouldNotContain("activeX", Case.Insensitive);
            entry.FullName.ShouldMatch(@"(\.xml|\.rels)$");
            foreach (var element in Elements(entry))
            {
                ForbiddenElements.ShouldNotContain(element.LocalName, $"{entry.FullName} has <{element.Name}>");
                if (element.LocalName == "Relationship")
                {
                    element.GetAttribute("TargetMode").ShouldNotBe("External", $"{entry.FullName} has an external relationship");
                    element.GetAttribute("Target").ShouldNotContain(":", Case.Sensitive, $"{entry.FullName} points outside the package");
                }

                if (element.LocalName is "Override" or "Default")
                {
                    AllowedContentTypes.ShouldContain(element.GetAttribute("ContentType"));
                }

                if (element.LocalName == "fld")
                {
                    element.GetAttribute("type").ShouldBe("slidenum");
                }
            }
        }

        using var document = Open(bytes);
        document.PresentationPart!.ContentType.ShouldBe(PresentationMainContentType);
        document.DocumentType.ShouldBe(DocumentFormat.OpenXml.PresentationDocumentType.Presentation);
    }

    [Test]
    public void Xml_illegal_characters_are_removed_from_the_text()
    {
        var bytes = SampleDecks.Renderer().Render(
            "Titel\u0001",
            [new SlidePlan(SlideLayout.Title, "A\u0000B\u001Fc", "Unter\uD800titel", Notes: "N\u0002otiz")],
            DocumentCultures.For("de", "CH"));
        using var document = Open(bytes);

        Texts(Slides(document)[0]).ShouldBe(["ABc", "Untertitel"]);
        Slides(document)[0].NotesSlidePart!.NotesSlide.InnerText.ShouldContain("Notiz");
    }

    [Test]
    public void Every_text_and_background_pair_of_the_theme_has_a_contrast_of_at_least_four_and_a_half()
    {
        string[][] pairs =
        [
            [PowerPointTheme.Light1, PowerPointTheme.Dark2],
            [PowerPointTheme.Dark2, PowerPointTheme.Light2],
            [PowerPointTheme.Dark1, PowerPointTheme.Light2],
            [PowerPointTheme.Dark1, PowerPointTheme.Light1],
            [PowerPointTheme.Light1, PowerPointTheme.Accent1],
            [PowerPointTheme.MutedText, PowerPointTheme.Light1],
        ];

        foreach (var pair in pairs)
        {
            Contrast(pair[0], pair[1]).ShouldBeGreaterThanOrEqualTo(4.5, $"{pair[0]} on {pair[1]}");
        }
    }

    [Test]
    public void The_theme_uses_calibri_and_the_pennino_colours()
    {
        using var document = Open(Ordinary());
        var theme = document.PresentationPart!.SlideMasterParts.Single().ThemePart!.Theme;

        theme.Descendants<A.MajorFont>().Single().LatinFont!.Typeface!.Value.ShouldBe("Calibri");
        theme.Descendants<A.MinorFont>().Single().LatinFont!.Typeface!.Value.ShouldBe("Calibri");
        theme.Descendants<A.Accent1Color>().Single().RgbColorModelHex!.Val!.Value.ShouldBe("7D5FC4");
        theme.Descendants<A.Dark2Color>().Single().RgbColorModelHex!.Val!.Value.ShouldBe("6A4EAE");
    }

    private static byte[] Ordinary() => SampleDecks.Renderer().Render("Ergebnisse Q4 2026", SampleDecks.Ordinary(), DocumentCultures.For("de", "CH"));

    private static PresentationDocument Open(byte[] bytes) => PresentationDocument.Open(new MemoryStream(bytes), isEditable: false);

    private static List<SlidePart> Slides(PresentationDocument document)
    {
        var part = document.PresentationPart!;
        return part.Presentation.SlideIdList!.Elements<P.SlideId>().Select(id => (SlidePart)part.GetPartById(id.RelationshipId!.Value!)).ToList();
    }

    private static List<string> Texts(SlidePart slide) =>
        slide.Slide.Descendants<P.Shape>().Where(shape => shape.TextBody is not null).Select(shape => shape.TextBody!.InnerText).ToList();

    private static P.Shape? Placeholder(SlidePart slide, P.PlaceholderValues type) =>
        slide.Slide.Descendants<P.Shape>().FirstOrDefault(shape => shape.Descendants<P.PlaceholderShape>().SingleOrDefault()?.Type?.Value == type);

    private static P.TextBody Body(SlidePart slide, uint index) => slide.Slide.Descendants<P.Shape>()
        .Single(shape => shape.Descendants<P.PlaceholderShape>().Single().Index?.Value == index && shape.Descendants<P.PlaceholderShape>().Single().Type is null)
        .TextBody!;

    private static List<int> Sizes(P.TextBody body) => body.Descendants<A.RunProperties>().Select(run => run.FontSize!.Value).ToList();

    private static int TitleSize(SlidePart slide) =>
        (Placeholder(slide, P.PlaceholderValues.Title) ?? Placeholder(slide, P.PlaceholderValues.CenteredTitle))!
            .Descendants<A.RunProperties>().Single().FontSize!.Value;

    private static IEnumerable<XmlElement> Elements(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        var xml = new XmlDocument { XmlResolver = null };
        xml.Load(stream);
        return xml.SelectNodes("//*")!.Cast<XmlElement>().ToList();
    }

    private static double Contrast(string foreground, string background)
    {
        var first = Luminance(foreground);
        var second = Luminance(background);
        return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
    }

    private static double Luminance(string hex)
    {
        double Channel(int offset)
        {
            var value = Convert.ToInt32(hex.Substring(offset, 2), 16) / 255.0;
            return value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(0)) + (0.7152 * Channel(2)) + (0.0722 * Channel(4));
    }
}

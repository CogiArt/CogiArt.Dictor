// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Diagnostics;
using System.Text;
using Klacks.Pennino.Api.Domain.Exceptions;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Infrastructure.Preview;
using Klacks.Pennino.Tests.Documents;
using Klacks.Pennino.Api.Application.Services;
using Shouldly;

namespace Klacks.Pennino.Tests.Preview;

[TestFixture]
[Category("LibreOffice")]
public class LibreOfficePreviewConverterTests
{
    private const string PdfMagic = "%PDF";

    private string _workRoot = string.Empty;

    [SetUp]
    public void SetUp() => _workRoot = PreviewTestFolders.NewRoot();

    [TearDown]
    public void TearDown() => PreviewTestFolders.DeleteRoot(_workRoot);

    [Test]
    public async Task A_rendered_letter_converts_to_a_pdf_with_its_pages()
    {
        var converter = Converter(RequireSoffice());
        var letter = SampleLetters.Renderer().Render(SampleLetters.FullParsed());

        var watch = Stopwatch.StartNew();
        var pdf = await converter.ConvertToPdfAsync(letter, FileExtensions.Docx, CancellationToken.None);
        var firstSeconds = watch.Elapsed.TotalSeconds;
        watch.Restart();
        var again = await converter.ConvertToPdfAsync(letter, FileExtensions.Docx, CancellationToken.None);
        TestContext.Out.WriteLine($"LibreOffice conversion: first {firstSeconds:F1} s, second {watch.Elapsed.TotalSeconds:F1} s");

        Encoding.ASCII.GetString(pdf, 0, PdfMagic.Length).ShouldBe(PdfMagic);
        PdfPages.Count(pdf).ShouldBe(2);
        Encoding.ASCII.GetString(again, 0, PdfMagic.Length).ShouldBe(PdfMagic);
        Directory.EnumerateFileSystemEntries(_workRoot).ShouldBeEmpty();
    }

    [Test]
    public async Task A_cancelled_conversion_kills_LibreOffice_and_leaves_no_work_folder()
    {
        var converter = Converter(RequireSoffice());
        var deck = SampleDecks.Renderer().Render("Grenzfall", SampleDecks.WorstCase(), DocumentCultures.For("de", "CH"));
        using var cancel = new CancellationTokenSource();

        var conversion = converter.ConvertToPdfAsync(deck, FileExtensions.Pptx, cancel.Token);
        await WaitForWorkFolderAsync();
        cancel.Cancel();

        await Should.ThrowAsync<OperationCanceledException>(() => conversion);
        Directory.EnumerateFileSystemEntries(_workRoot).ShouldBeEmpty();
    }

    [Test]
    public async Task Parallel_conversions_wait_for_each_other_and_both_succeed()
    {
        var converter = Converter(RequireSoffice());
        var letter = SampleLetters.Renderer().Render(SampleLetters.FullParsed());

        var results = await Task.WhenAll(
            converter.ConvertToPdfAsync(letter, FileExtensions.Docx, CancellationToken.None),
            converter.ConvertToPdfAsync(letter, FileExtensions.Docx, CancellationToken.None));

        results.ShouldAllBe(pdf => pdf.Length > 0);
    }

    [Test]
    public async Task A_rendered_workbook_converts_to_a_pdf_that_shows_the_cached_total()
    {
        var converter = Converter(RequireSoffice());
        var workbook = SampleSheets.Renderer().Render("Kostenaufstellung Sommerfest", SampleSheets.Sheets(), DocumentCultures.For("de", "CH"));

        var pdf = await converter.ConvertToPdfAsync(workbook, FileExtensions.Xlsx, CancellationToken.None);

        Encoding.ASCII.GetString(pdf, 0, PdfMagic.Length).ShouldBe(PdfMagic);
        PdfPages.Count(pdf).ShouldBeGreaterThanOrEqualTo(2);
        using var document = UglyToad.PdfPig.PdfDocument.Open(pdf);
        var text = string.Concat(document.GetPages().Select(page => page.Text));
        text.ShouldContain("Posten");
        text.ShouldContain("=1+1");
        text.ShouldContain("Total");
        new string(text.Where(char.IsAsciiDigit).ToArray()).ShouldContain("280050");
    }

    [Test]
    public async Task A_rendered_title_slide_deck_converts_to_a_one_page_pdf()
    {
        var converter = Converter(RequireSoffice());
        var deck = SampleDecks.Renderer().Render("Ergebnisse Q4 2026", SampleDecks.TitleOnly(), DocumentCultures.For("de", "CH"));

        var pdf = await converter.ConvertToPdfAsync(deck, FileExtensions.Pptx, CancellationToken.None);

        Encoding.ASCII.GetString(pdf, 0, PdfMagic.Length).ShouldBe(PdfMagic);
        using var document = UglyToad.PdfPig.PdfDocument.Open(pdf);
        document.NumberOfPages.ShouldBe(1);
        document.GetPage(1).Text.ShouldContain("Ergebnisse");
    }

    [Test]
    public async Task A_rendered_deck_converts_to_one_page_per_slide_in_calibri_metrics_without_link_annotations()
    {
        var converter = Converter(RequireSoffice());
        List<SlidePlan> slides = [.. SampleDecks.Ordinary()];
        slides.Insert(slides.Count - 1, new SlidePlan(SlideLayout.Bullets, "Links", Bullets: [new SlideBullet("Mehr unter https://example.com und www.example.org", 0)]));
        var deck = SampleDecks.Renderer().Render("Ergebnisse Q4 2026", slides, DocumentCultures.For("de", "CH"));

        var pdf = await converter.ConvertToPdfAsync(deck, FileExtensions.Pptx, CancellationToken.None);

        using var document = UglyToad.PdfPig.PdfDocument.Open(pdf);
        document.NumberOfPages.ShouldBe(slides.Count);
        var pages = document.GetPages().ToList();
        for (var index = 0; index < slides.Count; index++)
        {
            pages[index].Text.ShouldContain(slides[index].Title, Case.Sensitive);
        }

        pages.SelectMany(page => page.Letters).Where(letter => letter.Value is not ("•" or "–")).Select(letter => letter.FontName).Distinct()
            .ShouldAllBe(font => font.Contains("Calibri", StringComparison.Ordinal) || font.Contains("Carlito", StringComparison.Ordinal));
        pages.SelectMany(page => page.GetAnnotations())
            .ShouldNotContain(annotation => annotation.Type == UglyToad.PdfPig.Annotations.AnnotationType.Link);
        Encoding.Latin1.GetString(pdf).ShouldNotContain("/Link");
    }

    [Test]
    public async Task The_worst_case_deck_stays_inside_every_page_at_the_chosen_font_steps()
    {
        var converter = Converter(RequireSoffice());
        var deck = SampleDecks.Renderer().Render("Grenzfall", SampleDecks.WorstCase(), DocumentCultures.For("de", "CH"));

        var pdf = await converter.ConvertToPdfAsync(deck, FileExtensions.Pptx, CancellationToken.None);

        using var document = UglyToad.PdfPig.PdfDocument.Open(pdf);
        document.NumberOfPages.ShouldBe(SampleDecks.WorstCase().Count);
        foreach (var page in document.GetPages())
        {
            foreach (var letter in page.Letters.Where(letter => !string.IsNullOrWhiteSpace(letter.Value)))
            {
                letter.GlyphRectangle.Left.ShouldBeGreaterThanOrEqualTo(0);
                letter.GlyphRectangle.Right.ShouldBeLessThanOrEqualTo(page.Width);
                letter.GlyphRectangle.Bottom.ShouldBeGreaterThanOrEqualTo(0);
                letter.GlyphRectangle.Top.ShouldBeLessThanOrEqualTo(page.Height);
            }

            TestContext.Out.WriteLine(
                $"Page {page.Number}: sizes {string.Join(", ", page.Letters.Select(letter => Math.Round(letter.PointSize)).Distinct().Order())}");
        }

        var bulletSizes = document.GetPage(3).Letters.Select(letter => Math.Round(letter.PointSize)).Distinct().ToList();
        bulletSizes.ShouldContain(18);
        bulletSizes.ShouldContain(14);
    }

    [Test]
    public async Task Only_Word_Excel_and_PowerPoint_files_are_converted()
    {
        var converter = Converter(Path.Combine(Path.GetTempPath(), "no-libreoffice-here", "soffice.exe"));

        await Should.ThrowAsync<ArgumentException>(() => converter.ConvertToPdfAsync([1, 2, 3], ".exe", CancellationToken.None));
    }

    [Test]
    public async Task A_missing_soffice_gives_a_preview_error()
    {
        var converter = Converter(Path.Combine(Path.GetTempPath(), "no-libreoffice-here", "soffice.exe"));

        await Should.ThrowAsync<PreviewConversionException>(() => converter.ConvertToPdfAsync([1, 2, 3], FileExtensions.Docx, CancellationToken.None));
    }

    [Test]
    public void The_profile_is_passed_as_a_file_url_with_forward_slashes()
    {
        var url = LibreOfficePreviewConverter.ProfileUrl(null);

        url.ShouldStartWith("file:///");
        url.ShouldEndWith("/Klacks.Pennino/lo-profile");
        url.ShouldNotContain("\\");
    }

    private static string RequireSoffice()
    {
        var path = PreviewSettings.DefaultSofficePath;
        if (!File.Exists(path))
        {
            Assert.Ignore($"LibreOffice is not installed at {path}.");
        }

        return path;
    }

    private LibreOfficePreviewConverter Converter(string sofficePath) => PreviewTestFolders.Converter(_workRoot, sofficePath);

    private async Task WaitForWorkFolderAsync()
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!(Directory.Exists(_workRoot) && Directory.EnumerateFiles(_workRoot, "document.*", SearchOption.AllDirectories).Any()))
        {
            if (DateTime.UtcNow > deadline)
            {
                Assert.Fail("The conversion never wrote its input file.");
            }

            await Task.Delay(20);
        }

        await Task.Delay(300);
    }
}

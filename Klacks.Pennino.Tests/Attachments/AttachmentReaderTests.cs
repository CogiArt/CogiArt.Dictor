// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Infrastructure.Attachments;
using Klacks.Pennino.Tests.Architecture;
using Shouldly;

namespace Klacks.Pennino.Tests.Attachments;

/// <summary>
/// Kind by content, text extraction per kind, and the bounds of the extraction (size, page cap, zip bomb, character cap).
/// </summary>
[TestFixture]
public class AttachmentReaderTests
{
    private const int Plenty = AttachmentLimits.MaxTextCharsPerMessage;
    private const int WindowsLatinCodePage = 1252;

    private readonly AttachmentReader _reader = new();

    [Test]
    public async Task A_word_offer_of_pennino_gives_its_text_with_the_positions_table_as_lines()
    {
        var result = await ReadAsync("offerte.docx", AttachmentFixtures.OfferDocx());

        result.ErrorCode.ShouldBeNull();
        result.Kind.ShouldBe(AttachmentKind.Docx);
        result.Text.ShouldContain("Gerne unterbreiten wir Ihnen folgendes Angebot.");
        result.Text.ShouldContain("Beratungstag | 3 | Tag | 1'200.00 | 3'600.00");
        result.Text.ShouldContain("Sehr geehrte Frau Muster");
        result.Truncated.ShouldBeFalse();
    }

    [Test]
    public async Task A_text_pdf_gives_its_words_with_spaces_and_its_pages_in_order()
    {
        var result = await ReadAsync("alt.PDF", AttachmentFixtures.Pdf("Offerte fuer drei Beratungstage", "Zweite Seite"));

        result.Kind.ShouldBe(AttachmentKind.Pdf);
        result.Text.ShouldContain("Offerte fuer drei Beratungstage");
        result.Text.IndexOf("Zweite Seite", StringComparison.Ordinal).ShouldBeGreaterThan(result.Text.IndexOf("Offerte", StringComparison.Ordinal));
    }

    [Test]
    public async Task The_libre_office_sample_pdf_keeps_its_words_apart()
    {
        var bytes = await File.ReadAllBytesAsync(Path.Combine(RepositoryPaths.RepositoryRoot(), "docs", "samples", "sample-letter.pdf"));

        var result = await ReadAsync("sample-letter.pdf", bytes);

        result.ErrorCode.ShouldBeNull();
        result.Text.ShouldContain("Angebot Gartenpflege 2027");
        result.Text.ShouldContain("Rasen mähen von April bis Oktober");
    }

    [Test]
    public async Task Pages_after_the_page_cap_are_left_out_and_the_text_is_marked_truncated()
    {
        var pages = Enumerable.Range(1, AttachmentLimits.MaxPdfPages + 1).Select(number => $"Seite {number}").ToArray();

        var result = await ReadAsync("lang.pdf", AttachmentFixtures.Pdf(pages));

        result.ErrorCode.ShouldBeNull();
        result.Truncated.ShouldBeTrue();
        result.Text.ShouldContain($"Seite {AttachmentLimits.MaxPdfPages}");
        result.Text.ShouldNotContain($"Seite {AttachmentLimits.MaxPdfPages + 1}");
    }

    [Test]
    public async Task A_pdf_without_a_text_layer_is_refused_as_empty()
    {
        (await ReadAsync("scan.pdf", AttachmentFixtures.Pdf(string.Empty))).ErrorCode.ShouldBe("attachmentEmpty");
    }

    [Test]
    public async Task A_damaged_pdf_is_unreadable()
    {
        (await ReadAsync("kaputt.pdf", AttachmentFixtures.Utf8("%PDF-1.7\nnothing else here"))).ErrorCode.ShouldBe("attachmentUnreadable");
    }

    [TestCase("notiz.txt", AttachmentKind.Text)]
    [TestCase("ticket.md", AttachmentKind.Markdown)]
    public async Task Utf8_text_and_markdown_are_taken_with_lf_line_ends(string name, AttachmentKind kind)
    {
        var result = await ReadAsync(name, [0xEF, 0xBB, 0xBF, .. AttachmentFixtures.Utf8("# Titel\r\nGrüsse aus Zürich\r\n")]);

        result.Kind.ShouldBe(kind);
        result.Text.ShouldBe("# Titel\nGrüsse aus Zürich");
    }

    [Test]
    public async Task A_windows_1252_text_is_decoded()
    {
        var bytes = CodePagesEncodingProvider.Instance.GetEncoding(WindowsLatinCodePage)!.GetBytes("Freundliche Grüsse");

        (await ReadAsync("alt.txt", bytes)).Text.ShouldBe("Freundliche Grüsse");
    }

    [Test]
    public async Task A_utf16_text_with_byte_order_mark_is_decoded()
    {
        var bytes = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes("Hallo Welt")).ToArray();

        (await ReadAsync("ps.txt", bytes)).Text.ShouldBe("Hallo Welt");
    }

    [TestCase("tool.pdf")]
    [TestCase("tool.txt")]
    [TestCase("tool.md")]
    [TestCase("tool.docx")]
    [TestCase("tool.exe")]
    [TestCase("tool")]
    public async Task A_renamed_program_is_refused_whatever_its_extension(string name)
    {
        (await ReadAsync(name, AttachmentFixtures.RenamedProgram())).ErrorCode.ShouldBe("attachmentType");
    }

    [TestCase("brief.doc")]
    [TestCase("bild.png")]
    [TestCase("tabelle.xlsx")]
    public async Task Other_extensions_are_refused_even_with_text_content(string name)
    {
        (await ReadAsync(name, AttachmentFixtures.Utf8("plain text"))).ErrorCode.ShouldBe("attachmentType");
    }

    [Test]
    public async Task A_pdf_named_docx_is_refused()
    {
        (await ReadAsync("offerte.docx", AttachmentFixtures.Pdf("Text"))).ErrorCode.ShouldBe("attachmentType");
    }

    [Test]
    public async Task Text_with_control_characters_is_unreadable()
    {
        (await ReadAsync("x.txt", AttachmentFixtures.Utf8("ok\u0007bell"))).ErrorCode.ShouldBe("attachmentUnreadable");
    }

    [Test]
    public async Task A_docx_part_over_the_unpacked_part_limit_is_refused_before_reading()
    {
        var bomb = AttachmentFixtures.ZipBomb(AttachmentLimits.MaxDocxPartBytes / (1024 * 1024) + 1);

        bomb.Length.ShouldBeLessThan(AttachmentLimits.MaxFileBytes);
        (await ReadAsync("bombe.docx", bomb)).ErrorCode.ShouldBe("attachmentTooLarge");
    }

    [Test]
    public async Task A_docx_over_the_total_unpacked_limit_is_refused_before_reading()
    {
        var bomb = AttachmentFixtures.ZipBomb(entryMegabytes: 18, entries: 3);

        (await ReadAsync("bombe.docx", bomb)).ErrorCode.ShouldBe("attachmentTooLarge");
    }

    [Test]
    public async Task A_zip_that_is_no_word_document_is_unreadable()
    {
        (await ReadAsync("x.docx", AttachmentFixtures.ZipBomb(entryMegabytes: 1))).ErrorCode.ShouldBe("attachmentUnreadable");
    }

    [Test]
    public async Task A_file_over_ten_megabytes_is_refused()
    {
        var bytes = new byte[AttachmentLimits.MaxFileBytes + 1];
        Array.Fill(bytes, (byte)'a');

        (await ReadAsync("gross.txt", bytes)).ErrorCode.ShouldBe("attachmentTooLarge");
    }

    [Test]
    public async Task Text_over_the_wanted_characters_is_cut_and_marked()
    {
        var result = await _reader.ReadAsync(new AttachmentUpload("lang.md", AttachmentFixtures.Utf8("0123456789abcdef")), 10, CancellationToken.None);

        result.Text.ShouldBe("0123456789");
        result.Truncated.ShouldBeTrue();
    }

    [Test]
    public async Task A_docx_nested_deeper_than_the_limit_is_refused_before_the_document_reader()
    {
        var deep = AttachmentFixtures.OfferDocxWithPart("word/document.xml", AttachmentFixtures.DeepDocumentXml(100000));

        (await ReadAsync("tief.docx", deep)).ErrorCode.ShouldBe("attachmentUnreadable");
    }

    [Test]
    public async Task A_docx_nested_within_the_limit_is_read()
    {
        var nested = AttachmentFixtures.OfferDocxWithPart(
            "word/document.xml", AttachmentFixtures.DeepDocumentXml(AttachmentLimits.MaxDocxXmlDepth / 2 - 2));

        (await ReadAsync("flach.docx", nested)).ErrorCode.ShouldBe("attachmentEmpty");
    }

    [Test]
    public async Task A_docx_with_an_oversized_metadata_part_is_refused()
    {
        var bloated = AttachmentFixtures.OfferDocxWithPart(
            "docProps/custom.xml", AttachmentFixtures.LargeXml(AttachmentLimits.MaxDocxPartBytes + 1));

        (await ReadAsync("meta.docx", bloated)).ErrorCode.ShouldBe("attachmentTooLarge");
    }

    [Test]
    public async Task A_docx_whose_zip_directory_under_declares_a_part_is_refused_by_the_real_bytes()
    {
        var large = AttachmentFixtures.OfferDocxWithPart("word/document.xml", AttachmentFixtures.LargeXml(AttachmentLimits.MaxDocxPartBytes + 1));
        var lying = AttachmentFixtures.UnderDeclare(large, "word/document.xml", 100);

        (await ReadAsync("luege.docx", lying)).ErrorCode.ShouldBeOneOf("attachmentTooLarge", "attachmentUnreadable");
    }

    [Test]
    public async Task A_pdf_with_a_compression_bomb_in_its_content_stream_is_refused_as_too_large()
    {
        var bomb = AttachmentFixtures.PdfWithInflatingStream(AttachmentLimits.MaxPdfStreamBytes + 1024 * 1024);

        bomb.Length.ShouldBeLessThan(AttachmentLimits.MaxFileBytes / 100);
        (await ReadAsync("bombe.pdf", bomb)).ErrorCode.ShouldBe("attachmentTooLarge");
    }

    [Test]
    public async Task A_pdf_with_a_normal_content_stream_passes_the_stream_check()
    {
        var normal = AttachmentFixtures.PdfWithInflatingStream(1024);

        (await ReadAsync("normal.pdf", normal)).ErrorCode.ShouldNotBe("attachmentTooLarge");
    }

    [Test]
    public async Task While_every_extraction_slot_is_taken_a_file_is_refused_as_busy_and_a_finished_read_gives_its_slot_back()
    {
        for (var slot = 0; slot < AttachmentLimits.MaxConcurrentExtractions; slot++)
        {
            AttachmentReader.Workers.Wait();
        }

        AttachmentReadResult busy;
        try
        {
            busy = await ReadAsync("a.txt", AttachmentFixtures.Utf8("Hallo"));
        }
        finally
        {
            AttachmentReader.Workers.Release(AttachmentLimits.MaxConcurrentExtractions);
        }

        var read = await ReadAsync("a.txt", AttachmentFixtures.Utf8("Hallo"));

        busy.ErrorCode.ShouldBe("attachmentBusy");
        read.Text.ShouldBe("Hallo");
        AttachmentReader.Workers.CurrentCount.ShouldBe(AttachmentLimits.MaxConcurrentExtractions);
    }

    private Task<AttachmentReadResult> ReadAsync(string name, byte[] bytes) =>
        _reader.ReadAsync(new AttachmentUpload(name, bytes), Plenty, CancellationToken.None);
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.IO.Compression;
using System.Text;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Models;
using Klacks.Pennino.Api.Infrastructure.Documents;
using Klacks.Pennino.Tests.Documents;
using Klacks.Pennino.Tests.Llm;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Klacks.Pennino.Tests.Attachments;

/// <summary>
/// Attachment files made in the test: an offer rendered by Pennino's own Word renderer (content controls and a positions table), a
/// small text PDF made with PdfPig's builder, zip bombs dressed as .docx and a renamed program.
/// </summary>
internal static class AttachmentFixtures
{
    private const double FontSize = 12;
    private const double Left = 50;
    private const double Top = 750;
    private const int Megabyte = 1024 * 1024;

    private static readonly OwnerProfile Profile = new()
    {
        Sender = "Klacks Software\nMusterweg 1\n8000 Zürich",
        Place = "Zürich",
        Signature = "Hans Muster",
        Language = "de",
    };

    internal static byte[] OfferDocx()
    {
        var plan = PlanAnswerParser.Parse(PlanAnswers.Offer, "de").Plan!.Draft!;
        return SampleLetters.Renderer().Render(new WordContentBuilder(new MarkdownBlockParser()).Build(plan, Profile));
    }

    /// <param name="pages">The text of every page (one line each); an empty string makes a page without text</param>
    internal static byte[] Pdf(params string[] pages)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        foreach (var text in pages)
        {
            var page = builder.AddPage(PageSize.A4);
            if (text.Length > 0)
            {
                page.AddText(text, FontSize, new UglyToad.PdfPig.Core.PdfPoint(Left, Top), font);
            }
        }

        return builder.Build();
    }

    internal static byte[] RenamedProgram()
    {
        var bytes = new byte[4096];
        bytes[0] = (byte)'M';
        bytes[1] = (byte)'Z';
        return bytes;
    }

    /// <param name="entryMegabytes">The unpacked size of every entry</param>
    /// <param name="entries">The number of entries</param>
    internal static byte[] ZipBomb(int entryMegabytes, int entries = 1)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var block = new byte[Megabyte];
            Array.Fill(block, (byte)' ');
            for (var index = 0; index < entries; index++)
            {
                using var entry = archive.CreateEntry($"word/part{index}.xml", CompressionLevel.SmallestSize).Open();
                for (var written = 0; written < entryMegabytes; written++)
                {
                    entry.Write(block);
                }
            }
        }

        return stream.ToArray();
    }

    internal static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);
}

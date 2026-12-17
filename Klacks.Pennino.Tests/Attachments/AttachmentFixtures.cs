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

    /// <summary>Pennino's offer with one part replaced (or added) by the given bytes.</summary>
    internal static byte[] OfferDocxWithPart(string partName, byte[] content)
    {
        using var stream = new MemoryStream();
        stream.Write(OfferDocx());
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Update, leaveOpen: true))
        {
            archive.GetEntry(partName)?.Delete();
            using var entry = archive.CreateEntry(partName, CompressionLevel.SmallestSize).Open();
            entry.Write(content);
        }

        return stream.ToArray();
    }

    /// <summary>A body nested <paramref name="depth"/> elements deep (well-formed XML).</summary>
    internal static byte[] DeepDocumentXml(int depth)
    {
        var xml = new StringBuilder("<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>");
        for (var level = 0; level < depth; level++)
        {
            xml.Append("<w:sdt><w:sdtContent>");
        }

        for (var level = 0; level < depth; level++)
        {
            xml.Append("</w:sdtContent></w:sdt>");
        }

        return Encoding.UTF8.GetBytes(xml.Append("</w:body></w:document>").ToString());
    }

    /// <summary>A well-formed XML part of about the given size.</summary>
    internal static byte[] LargeXml(int bytes) =>
        Encoding.UTF8.GetBytes("<x>" + new string('a', bytes) + "</x>");

    /// <summary>
    /// Rewrites the unpacked size of one entry in the local header and in the central directory, so the zip directory under-declares
    /// it (the archive must have been written to a seekable stream: no data descriptors).
    /// </summary>
    internal static byte[] UnderDeclare(byte[] zip, string entryName, uint declaredSize)
    {
        const uint CentralSignature = 0x02014b50;
        const int CentralNameLengthOffset = 28;
        const int CentralExtraLengthOffset = 30;
        const int CentralCommentLengthOffset = 32;
        const int CentralSizeOffset = 24;
        const int CentralLocalOffset = 42;
        const int CentralNameOffset = 46;
        const int LocalSizeOffset = 22;
        var bytes = (byte[])zip.Clone();
        var name = Encoding.UTF8.GetBytes(entryName);
        for (var index = 0; index + CentralNameOffset < bytes.Length; index++)
        {
            if (BitConverter.ToUInt32(bytes, index) != CentralSignature)
            {
                continue;
            }

            var nameLength = BitConverter.ToUInt16(bytes, index + CentralNameLengthOffset);
            if (bytes.AsSpan(index + CentralNameOffset, nameLength).SequenceEqual(name))
            {
                BitConverter.GetBytes(declaredSize).CopyTo(bytes, index + CentralSizeOffset);
                var local = (int)BitConverter.ToUInt32(bytes, index + CentralLocalOffset);
                BitConverter.GetBytes(declaredSize).CopyTo(bytes, local + LocalSizeOffset);
                return bytes;
            }

            index += CentralNameOffset + nameLength + BitConverter.ToUInt16(bytes, index + CentralExtraLengthOffset)
                + BitConverter.ToUInt16(bytes, index + CentralCommentLengthOffset) - 1;
        }

        throw new InvalidOperationException($"No entry {entryName}.");
    }

    /// <summary>A one-page PDF whose content stream is Flate-compressed and unpacks to the given number of bytes.</summary>
    internal static byte[] PdfWithInflatingStream(int unpackedBytes)
    {
        using var packed = new MemoryStream();
        using (var zlib = new ZLibStream(packed, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            var block = new byte[Megabyte];
            Array.Fill(block, (byte)' ');
            for (var written = 0; written < unpackedBytes; written += block.Length)
            {
                zlib.Write(block, 0, Math.Min(block.Length, unpackedBytes - written));
            }
        }

        var data = packed.ToArray();
        using var pdf = new MemoryStream();
        void Write(string text) => pdf.Write(Encoding.ASCII.GetBytes(text));
        Write("%PDF-1.4\n1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        Write("2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");
        Write("3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R >>\nendobj\n");
        Write($"4 0 obj\n<< /Length {data.Length} /Filter /FlateDecode >>\nstream\n");
        pdf.Write(data);
        Write("\nendstream\nendobj\ntrailer\n<< /Root 1 0 R >>\n%%EOF\n");
        return pdf.ToArray();
    }
}

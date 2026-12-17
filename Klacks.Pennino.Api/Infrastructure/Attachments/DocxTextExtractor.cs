// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.IO.Compression;
using System.Text;
using System.Xml;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Exceptions;

namespace Klacks.Pennino.Api.Infrastructure.Attachments;

/// <summary>
/// Extracts the text of a Word document (.docx only; macro documents and templates are refused). Before the Open XML reader runs, the
/// package is unpacked once while the real bytes are counted (the sizes in the zip directory are not trusted): at most
/// <see cref="AttachmentLimits.MaxDocxEntries"/> entries, every XML part (also the package metadata) at most
/// <see cref="AttachmentLimits.MaxDocxPartBytes"/>, all parts together at most <see cref="AttachmentLimits.MaxDocxUnpackedBytes"/>
/// (zip bomb), and every XML part is read once with a streaming reader that refuses a DTD and nesting deeper than
/// <see cref="AttachmentLimits.MaxDocxXmlDepth"/> (a deep tree would overflow the stack of the document reader, which cannot be caught).
/// The Open XML reader is limited to the same part size. The body is walked in document order: every paragraph
/// (also inside content controls) is a line, every table row a line with its cells separated by <c> | </c>, so the positions table of
/// an offer stays readable. Tabs and line breaks inside a paragraph are kept.
/// </summary>
public static class DocxTextExtractor
{
    private const string CellSeparator = " | ";
    private const char NewLine = '\n';
    private const char Tab = '\t';
    private const char Space = ' ';
    private const string XmlExtension = ".xml";
    private const string RelationshipsExtension = ".rels";

    private static readonly XmlReaderSettings XmlCheckSettings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        IgnoreComments = true,
        IgnoreWhitespace = true,
    };

    /// <param name="bytes">The .docx package</param>
    /// <param name="maxChars">The most characters wanted; the walk stops after them</param>
    public static string Extract(byte[] bytes, int maxChars, CancellationToken cancellationToken)
    {
        CheckPackageSize(bytes);
        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            using var document = WordprocessingDocument.Open(
                stream, false, new OpenSettings { MaxCharactersInPart = AttachmentLimits.MaxDocxPartBytes });
            if (document.DocumentType != WordprocessingDocumentType.Document)
            {
                throw new AttachmentUnreadableException();
            }

            var body = document.MainDocumentPart?.Document?.Body ?? throw new AttachmentUnreadableException();
            var text = new StringBuilder();
            Walk(body, text, maxChars, cancellationToken);
            return text.ToString();
        }
        catch (Exception exception) when (exception is not (OperationCanceledException or AttachmentUnreadableException))
        {
            throw new AttachmentUnreadableException();
        }
    }

    private static void CheckPackageSize(byte[] bytes)
    {
        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            if (archive.Entries.Count > AttachmentLimits.MaxDocxEntries)
            {
                throw new AttachmentUnreadableException(tooLarge: true);
            }

            long total = 0;
            foreach (var entry in archive.Entries)
            {
                total += CheckEntry(entry, AttachmentLimits.MaxDocxUnpackedBytes - total);
            }
        }
        catch (Exception exception) when (exception is InvalidDataException or XmlException or IOException)
        {
            throw new AttachmentUnreadableException();
        }
    }

    private static long CheckEntry(ZipArchiveEntry entry, long remaining)
    {
        var isXml = entry.FullName.EndsWith(XmlExtension, StringComparison.OrdinalIgnoreCase)
            || entry.FullName.EndsWith(RelationshipsExtension, StringComparison.OrdinalIgnoreCase);
        var limit = isXml ? Math.Min(AttachmentLimits.MaxDocxPartBytes, remaining) : remaining;
        using var counted = new CountingReadStream(entry.Open(), limit);
        if (isXml)
        {
            using var reader = XmlReader.Create(counted, XmlCheckSettings);
            while (reader.Read())
            {
                if (reader.Depth > AttachmentLimits.MaxDocxXmlDepth)
                {
                    throw new AttachmentUnreadableException();
                }
            }
        }
        else
        {
            counted.CopyTo(Stream.Null);
        }

        return counted.BytesRead;
    }

    private static void Walk(OpenXmlElement container, StringBuilder text, int maxChars, CancellationToken cancellationToken)
    {
        foreach (var element in container.ChildElements)
        {
            if (text.Length > maxChars)
            {
                return;
            }

            cancellationToken.ThrowIfCancellationRequested();
            switch (element)
            {
                case Paragraph paragraph:
                    AppendLine(text, ParagraphText(paragraph));
                    break;
                case Table table:
                    foreach (var row in table.Elements<TableRow>())
                    {
                        AppendLine(text, string.Join(CellSeparator, row.Elements<TableCell>().Select(CellText)));
                    }

                    break;
                default:
                    Walk(element, text, maxChars, cancellationToken);
                    break;
            }
        }
    }

    private static void AppendLine(StringBuilder text, string line)
    {
        text.Append(line.TrimEnd()).Append(NewLine);
    }

    private static string CellText(TableCell cell) =>
        string.Join(Space, cell.Descendants<Paragraph>().Select(ParagraphText).Where(line => line.Length > 0)).Trim();

    private static string ParagraphText(Paragraph paragraph)
    {
        var line = new StringBuilder();
        foreach (var element in paragraph.Descendants())
        {
            switch (element)
            {
                case Text run:
                    line.Append(run.Text);
                    break;
                case TabChar:
                    line.Append(Tab);
                    break;
                case Break or CarriageReturn:
                    line.Append(NewLine);
                    break;
            }
        }

        return line.ToString();
    }
}

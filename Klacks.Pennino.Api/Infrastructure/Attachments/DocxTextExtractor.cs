// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.IO.Compression;
using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Exceptions;

namespace Klacks.Pennino.Api.Infrastructure.Attachments;

/// <summary>
/// Extracts the text of a Word document (.docx only; macro documents and templates are refused). Before anything is unpacked the zip
/// directory is checked: at most <see cref="AttachmentLimits.MaxDocxEntries"/> entries, each at most
/// <see cref="AttachmentLimits.MaxDocxPartBytes"/> and all together at most <see cref="AttachmentLimits.MaxDocxUnpackedBytes"/>
/// unpacked (zip bomb); the Open XML reader is limited to the same part size. The body is walked in document order: every paragraph
/// (also inside content controls) is a line, every table row a line with its cells separated by <c> | </c>, so the positions table of
/// an offer stays readable. Tabs and line breaks inside a paragraph are kept.
/// </summary>
public static class DocxTextExtractor
{
    private const string CellSeparator = " | ";
    private const char NewLine = '\n';
    private const char Tab = '\t';
    private const char Space = ' ';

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
                if (entry.Length > AttachmentLimits.MaxDocxPartBytes)
                {
                    throw new AttachmentUnreadableException(tooLarge: true);
                }

                total += entry.Length;
                if (total > AttachmentLimits.MaxDocxUnpackedBytes)
                {
                    throw new AttachmentUnreadableException(tooLarge: true);
                }
            }
        }
        catch (InvalidDataException)
        {
            throw new AttachmentUnreadableException();
        }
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

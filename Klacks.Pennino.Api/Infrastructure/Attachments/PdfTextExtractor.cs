// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Exceptions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Klacks.Pennino.Api.Infrastructure.Attachments;

/// <summary>
/// Extracts the text layer of a PDF with PdfPig (Apache-2.0, managed code, no OCR): page by page in content order, at most
/// <see cref="AttachmentLimits.MaxPdfPages"/> pages (further pages are left out and the text is marked truncated), stopping early once
/// the wanted characters are reached; the cancellation is checked before every page. Before PdfPig
/// opens the file, <see cref="PdfStreamCheck"/> refuses a compression bomb in a non-image stream. A damaged or encrypted PDF is unreadable.
/// </summary>
public static class PdfTextExtractor
{
    private const string PageSeparator = "\n\n";

    /// <param name="bytes">The PDF</param>
    /// <param name="maxChars">The most characters wanted</param>
    /// <returns>The text and whether pages were left out</returns>
    public static (string Text, bool PagesCut) Extract(byte[] bytes, int maxChars, CancellationToken cancellationToken)
    {
        PdfStreamCheck.Check(bytes);
        try
        {
            using var document = PdfDocument.Open(bytes);
            var pageCount = document.NumberOfPages;
            var readable = Math.Min(pageCount, AttachmentLimits.MaxPdfPages);
            var text = new StringBuilder();
            for (var number = 1; number <= readable && text.Length <= maxChars; number++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var page = ContentOrderTextExtractor.GetText(document.GetPage(number));
                if (!string.IsNullOrWhiteSpace(page))
                {
                    if (text.Length > 0)
                    {
                        text.Append(PageSeparator);
                    }

                    text.Append(page.Trim());
                }
            }

            return (text.ToString(), pageCount > readable);
        }
        catch (Exception exception) when (exception is OperationCanceledException or AttachmentUnreadableException)
        {
            throw;
        }
        catch (Exception)
        {
            throw new AttachmentUnreadableException();
        }
    }
}

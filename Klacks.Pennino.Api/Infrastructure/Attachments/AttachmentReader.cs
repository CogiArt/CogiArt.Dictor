// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Exceptions;

namespace Klacks.Pennino.Api.Infrastructure.Attachments;

/// <summary>
/// Reads an attachment in memory: kind by <see cref="AttachmentSniffer"/>, text by the extractor of the kind on a worker thread, which
/// is given up after <see cref="AttachmentLimits.ExtractionTimeoutSeconds"/> (the extractors also check the cancellation between pages
/// and paragraphs). Line ends become LF; control characters other than tab and LF are removed (<see cref="SafeText"/>). Refusals: attachmentType (kind not allowed or content does not match the extension),
/// attachmentTooLarge (over the file size or unpacked beyond the limits), attachmentUnreadable (damaged, encrypted, not text, too
/// slow), attachmentEmpty (no text at all, for example a scanned PDF without text layer). Text over the wanted characters is cut and
/// marked truncated. Nothing is written to disk and nothing is logged.
/// </summary>
public sealed class AttachmentReader : IAttachmentReader
{
    private const string NewLine = "\n";

    private readonly TimeSpan _timeout = TimeSpan.FromSeconds(AttachmentLimits.ExtractionTimeoutSeconds);

    public async Task<AttachmentReadResult> ReadAsync(AttachmentUpload upload, int maxChars, CancellationToken cancellationToken)
    {
        if (upload.Bytes.Length > AttachmentLimits.MaxFileBytes)
        {
            return AttachmentReadResult.Refused(ErrorCodes.AttachmentTooLarge);
        }

        if (AttachmentSniffer.Detect(upload.FileName, upload.Bytes) is not { } kind)
        {
            return AttachmentReadResult.Refused(ErrorCodes.AttachmentType);
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(_timeout);
        string text;
        bool pagesCut;
        try
        {
            (text, pagesCut) = await Task.Run(() => Extract(kind, upload.Bytes, maxChars, limit.Token), limit.Token)
                .WaitAsync(_timeout, cancellationToken);
        }
        catch (AttachmentUnreadableException exception)
        {
            return AttachmentReadResult.Refused(exception.TooLarge ? ErrorCodes.AttachmentTooLarge : ErrorCodes.AttachmentUnreadable);
        }
        catch (Exception exception) when ((exception is TimeoutException or OperationCanceledException) && !cancellationToken.IsCancellationRequested)
        {
            return AttachmentReadResult.Refused(ErrorCodes.AttachmentUnreadable);
        }

        text = SafeText.WithoutControlCharacters(text.ReplaceLineEndings(NewLine)).Trim();
        if (text.Length == 0)
        {
            return AttachmentReadResult.Refused(ErrorCodes.AttachmentEmpty);
        }

        var cut = text.Length > maxChars;
        return new AttachmentReadResult(kind, SafeText.Cut(text, maxChars), cut || pagesCut, null);
    }

    private static (string Text, bool PagesCut) Extract(AttachmentKind kind, byte[] bytes, int maxChars, CancellationToken cancellationToken) =>
        kind switch
        {
            AttachmentKind.Pdf => PdfTextExtractor.Extract(bytes, maxChars, cancellationToken),
            AttachmentKind.Docx => (DocxTextExtractor.Extract(bytes, maxChars, cancellationToken), false),
            _ => (PlainTextDecoder.Decode(bytes), false),
        };
}

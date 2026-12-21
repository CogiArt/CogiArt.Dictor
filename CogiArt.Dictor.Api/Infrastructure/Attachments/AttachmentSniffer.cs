// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Infrastructure.Attachments;

/// <summary>
/// Decides the kind of an upload by its content, and the extension must agree: <c>.pdf</c> needs the PDF signature in the first
/// 1024 bytes, <c>.docx</c> the zip signature at the start (the Word package itself is checked when it is read), <c>.txt</c> and
/// <c>.md</c> text without NUL bytes (decoding is checked when it is read). Any other extension, or content of another kind (for example
/// a renamed program, which starts with <c>MZ</c> and holds NUL bytes), is refused.
/// </summary>
public static class AttachmentSniffer
{
    private const int PdfSignatureWindow = 1024;
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();
    private static readonly byte[] ZipSignature = [0x50, 0x4B, 0x03, 0x04];
    private const string PdfExtension = ".pdf";
    private const string DocxExtension = ".docx";
    private const string TextExtension = ".txt";
    private const string MarkdownExtension = ".md";

    /// <param name="fileName">The uploaded name (only its extension counts)</param>
    /// <param name="bytes">The content</param>
    /// <returns>The kind, or null when the file is not one of the allowed kinds</returns>
    public static AttachmentKind? Detect(string fileName, ReadOnlySpan<byte> bytes)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            PdfExtension when IsPdf(bytes) => AttachmentKind.Pdf,
            DocxExtension when bytes.StartsWith(ZipSignature) => AttachmentKind.Docx,
            TextExtension when IsText(bytes) => AttachmentKind.Text,
            MarkdownExtension when IsText(bytes) => AttachmentKind.Markdown,
            _ => null,
        };
    }

    private static bool IsPdf(ReadOnlySpan<byte> bytes) =>
        bytes[..Math.Min(bytes.Length, PdfSignatureWindow)].IndexOf(PdfSignature) >= 0;

    private static bool IsText(ReadOnlySpan<byte> bytes) =>
        bytes.Length > 0 && (PlainTextDecoder.HasUtf16Mark(bytes) || bytes.IndexOf((byte)0) < 0);
}

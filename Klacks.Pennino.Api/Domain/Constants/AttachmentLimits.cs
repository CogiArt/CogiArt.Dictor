// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// Limits of the attachments of one owner message: 10 MB and 5 files per message, 60000 characters of extracted text per message
/// and per planning call (later text is cut and marked), and the bounds of the extraction itself: at most 100 PDF pages and 16 MB
/// unpacked per non-image PDF stream; for a DOCX at most 5 MB unpacked per XML part, XML nested at most 64 elements deep, 50 MB
/// unpacked in all and 1000 zip entries (real bytes counted before the Open XML reader runs); 10 s per file; at most 2 extractions at
/// a time in the whole process (a timed-out worker keeps its slot until it really ends).
/// </summary>
public static class AttachmentLimits
{
    private const int Megabyte = 1024 * 1024;

    public const int MaxFilesPerMessage = 5;
    public const int MaxFileBytes = 10 * Megabyte;
    public const int MaxTextCharsPerMessage = 60000;
    public const int MaxTextCharsPerPlanningCall = 60000;
    public const int MaxPdfPages = 100;
    public const int MaxPdfStreamBytes = 16 * Megabyte;
    public const int MaxDocxPartBytes = 5 * Megabyte;
    public const int MaxDocxXmlDepth = 64;
    public const long MaxDocxUnpackedBytes = 50L * Megabyte;
    public const int MaxDocxEntries = 1000;
    public const int ExtractionTimeoutSeconds = 10;
    public const int MaxConcurrentExtractions = 2;
    public const int FileNameMaxLength = 200;
}

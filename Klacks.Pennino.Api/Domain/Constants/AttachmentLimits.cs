// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// Limits of the attachments of one owner message: 10 MB and 5 files per message, 60000 characters of extracted text per message
/// and per planning call (later text is cut and marked), and the bounds of the extraction itself: at most 200 PDF pages, for a DOCX at
/// most 20 MB unpacked per part, 50 MB unpacked in all and 1000 zip entries (checked before reading), 10 s per file.
/// </summary>
public static class AttachmentLimits
{
    private const int Megabyte = 1024 * 1024;

    public const int MaxFilesPerMessage = 5;
    public const int MaxFileBytes = 10 * Megabyte;
    public const int MaxTextCharsPerMessage = 60000;
    public const int MaxTextCharsPerPlanningCall = 60000;
    public const int MaxPdfPages = 200;
    public const int MaxDocxPartBytes = 20 * Megabyte;
    public const long MaxDocxUnpackedBytes = 50L * Megabyte;
    public const int MaxDocxEntries = 1000;
    public const int ExtractionTimeoutSeconds = 10;
    public const int FileNameMaxLength = 200;
}

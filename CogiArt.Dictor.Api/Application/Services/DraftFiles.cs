// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// The primary file of a draft, the one its SHA-256 belongs to and a release files: the Word file, the Markdown file, the Excel
/// workbook or the PowerPoint deck. Every format is named explicitly; an unknown one throws instead of falling back to Word.
/// </summary>
public static class DraftFiles
{
    /// <param name="format">The format of the draft</param>
    public static DraftFileKind PrimaryKind(DraftFormat format) => format switch
    {
        DraftFormat.Docx => DraftFileKind.Docx,
        DraftFormat.Markdown => DraftFileKind.Markdown,
        DraftFormat.Xlsx => DraftFileKind.Xlsx,
        DraftFormat.Pptx => DraftFileKind.Pptx,
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown draft format."),
    };

    /// <param name="kind">A primary file kind</param>
    public static string ExtensionOf(DraftFileKind kind) => kind switch
    {
        DraftFileKind.Docx => FileExtensions.Docx,
        DraftFileKind.Markdown => FileExtensions.Markdown,
        DraftFileKind.Xlsx => FileExtensions.Xlsx,
        DraftFileKind.Pptx => FileExtensions.Pptx,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Only a Word, Markdown, Excel or PowerPoint file is a primary file."),
    };

    /// <param name="kind">A file kind</param>
    public static bool IsPrimary(DraftFileKind kind) => kind is DraftFileKind.Docx or DraftFileKind.Markdown or DraftFileKind.Xlsx or DraftFileKind.Pptx;
}

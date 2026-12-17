// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// The primary file of a draft, the one its SHA-256 belongs to and a release files: the Word file, or the Markdown file.
/// </summary>
public static class DraftFiles
{
    /// <param name="format">The format of the draft</param>
    public static DraftFileKind PrimaryKind(DraftFormat format) => format == DraftFormat.Markdown ? DraftFileKind.Markdown : DraftFileKind.Docx;

    /// <param name="kind">A primary file kind</param>
    public static string ExtensionOf(DraftFileKind kind) => kind switch
    {
        DraftFileKind.Docx => FileExtensions.Docx,
        DraftFileKind.Markdown => FileExtensions.Markdown,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Only a Word or Markdown file is a primary file."),
    };

    /// <param name="kind">A file kind</param>
    public static bool IsPrimary(DraftFileKind kind) => kind is DraftFileKind.Docx or DraftFileKind.Markdown;
}

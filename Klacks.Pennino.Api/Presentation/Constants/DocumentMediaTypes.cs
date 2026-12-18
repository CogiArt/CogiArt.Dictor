// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Presentation.Constants;

/// <summary>
/// The media types of the files the API hands out.
/// </summary>
public static class DocumentMediaTypes
{
    public const string Docx = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    public const string Pdf = "application/pdf";
    public const string Markdown = "text/markdown; charset=utf-8";
    public const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public const string Pptx = "application/vnd.openxmlformats-officedocument.presentationml.presentation";

    /// <param name="format">The format of a released document</param>
    public static string Of(DraftFormat format) => format switch
    {
        DraftFormat.Docx => Docx,
        DraftFormat.Markdown => Markdown,
        DraftFormat.Xlsx => Xlsx,
        DraftFormat.Pptx => Pptx,
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown draft format."),
    };
}

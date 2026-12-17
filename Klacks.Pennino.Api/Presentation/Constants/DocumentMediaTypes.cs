// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Presentation.Constants;

/// <summary>
/// The media types of the files the API hands out.
/// </summary>
public static class DocumentMediaTypes
{
    public const string Docx = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    public const string Pdf = "application/pdf";
    public const string Markdown = "text/markdown; charset=utf-8";
}

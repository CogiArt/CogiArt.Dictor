// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// The keys of the document templates Pennino offers: a letter, an offer and a note as Word files, a Markdown file (for example a
/// ticket text), a sheet as an Excel workbook and slides as a PowerPoint deck.
/// </summary>
public static class TemplateKeys
{
    public const string Letter = "letter";
    public const string Offer = "offer";
    public const string Note = "note";
    public const string Markdown = "markdown";
    public const string Sheet = "sheet";
    public const string Slides = "slides";
}

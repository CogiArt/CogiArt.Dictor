// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// The template fields of a draft, stored as JSON on the draft and returned with it. Which fields a template needs is in
/// <see cref="Services.TemplateCatalog"/>. For an offer <see cref="Positions"/> carry the server-computed line totals and
/// <see cref="Total"/> the server-computed grand total, <see cref="TotalText"/> the same amount as printed in the document (the
/// draft card shows it). <see cref="LanguageFallback"/> names the language the recipient or the person asked for when Dictor does
/// not offer it and wrote the document in English instead. <see cref="LanguageExpected"/> names the language the language rule
/// expected when the model kept another offered language also on its last answer (the draft card shows both). An Excel draft has
/// its <see cref="Title"/> and its checked <see cref="Sheets"/>; a PowerPoint draft its <see cref="Title"/>, optional
/// <see cref="Subtitle"/> and checked <see cref="Slides"/>. <see cref="SenderFromHouse"/>, <see cref="PlaceFromHouse"/> and <see cref="SignatureFromHouse"/> say that the
/// files of a letter or offer took their sender or place from the house (set by the server, never a value).
/// </summary>
public sealed record DraftFields
{
    public string? Subject { get; init; }

    public string? Title { get; init; }

    public string? Recipient { get; init; }

    public string? Salutation { get; init; }

    public string? Closing { get; init; }

    public string? Currency { get; init; }

    public string? ValidUntil { get; init; }

    public string? PaymentTerms { get; init; }

    public IReadOnlyList<OfferPosition>? Positions { get; init; }

    public decimal? Total { get; init; }

    public IReadOnlyList<SheetPlan>? Sheets { get; init; }

    public string? Subtitle { get; init; }

    public IReadOnlyList<SlidePlan>? Slides { get; init; }

    public string? Language { get; init; }

    public string? TotalText { get; init; }

    public string? LanguageFallback { get; init; }

    public string? LanguageExpected { get; init; }

    public bool? SenderFromHouse { get; init; }

    public bool? PlaceFromHouse { get; init; }

    public bool? SignatureFromHouse { get; init; }
}

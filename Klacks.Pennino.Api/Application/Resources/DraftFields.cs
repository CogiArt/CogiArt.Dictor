// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The template fields of a draft, stored as JSON on the draft and returned with it. Which fields a template needs is in
/// <see cref="Services.TemplateCatalog"/>. For an offer <see cref="Positions"/> carry the server-computed line totals and
/// <see cref="Total"/> the server-computed grand total. An Excel draft has its <see cref="Title"/> and its checked
/// <see cref="Sheets"/>; a PowerPoint draft its <see cref="Title"/>, optional <see cref="Subtitle"/> and checked <see cref="Slides"/>.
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
}

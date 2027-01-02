// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Constants;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// The currency of a new offer. The one the order names stands first; then the one the offer had before, so an offer keeps its
/// money; then the one of the country of the owner's address; then the default.
/// </summary>
internal static class OfferCurrency
{
    /// <param name="stated">The currency of the plan, null when it names none</param>
    /// <param name="hadOffer">Whether the order has an offer already</param>
    /// <param name="before">The currency of that offer, null when it stored none</param>
    /// <param name="ofCountry">The currency of the owner's country, null when none is known</param>
    internal static string Choose(string? stated, bool hadOffer, string? before, string? ofCountry) =>
        stated ?? (hadOffer ? before : ofCountry) ?? OfferLimits.DefaultCurrency;
}

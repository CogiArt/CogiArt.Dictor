// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Constants;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Computes the money of an offer on the server: every line is quantity times unit price rounded to cents (half away from zero),
/// the grand total is the sum of the rounded lines. Model arithmetic is never used.
/// </summary>
public static class OfferCalculator
{
    /// <param name="quantity">The quantity of the position</param>
    /// <param name="unitPrice">The price of one unit</param>
    public static decimal LineTotal(decimal quantity, decimal unitPrice) =>
        Math.Round(quantity * unitPrice, OfferLimits.MoneyDecimals, MidpointRounding.AwayFromZero);

    /// <param name="positions">The positions with their computed line totals</param>
    public static decimal Total(IEnumerable<OfferPosition> positions) => positions.Sum(position => position.LineTotal);
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// Limits and defaults of an offer: number of positions, ranges of quantity and unit price, the default currency (an ISO code of
/// <see cref="CurrencyCodeLength"/> letters) and the decimals of money amounts.
/// </summary>
public static class OfferLimits
{
    public const int MaxPositions = 50;
    public const decimal MaxQuantity = 1_000_000m;
    public const decimal MaxUnitPrice = 1_000_000_000m;
    public const string DefaultCurrency = "CHF";
    public const int CurrencyCodeLength = 3;
    public const int MoneyDecimals = 2;
}

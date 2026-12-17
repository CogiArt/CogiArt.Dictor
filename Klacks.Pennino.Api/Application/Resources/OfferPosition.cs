// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// One position of an offer. <see cref="LineTotal"/> is always computed by the server (quantity times unit price, rounded to cents);
/// a value from the model is never used.
/// </summary>
public sealed record OfferPosition(string Description, decimal Quantity, string Unit, decimal UnitPrice, decimal LineTotal);

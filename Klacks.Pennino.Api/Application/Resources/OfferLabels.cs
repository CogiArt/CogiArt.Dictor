// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The printed labels of an offer in one language.
/// </summary>
public sealed record OfferLabels(
    string Position,
    string Description,
    string Quantity,
    string Unit,
    string UnitPrice,
    string LineTotal,
    string Total,
    string ValidUntil,
    string PaymentTerms);

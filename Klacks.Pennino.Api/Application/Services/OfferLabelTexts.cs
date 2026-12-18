// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// The offer labels in German and English.
/// </summary>
public static class OfferLabelTexts
{
    private static readonly OfferLabels German = new("Pos.", "Beschreibung", "Menge", "Einheit", "Preis", "Betrag", "Total", "Gültig bis", "Zahlungsbedingungen");
    private static readonly OfferLabels English = new("No.", "Description", "Quantity", "Unit", "Price", "Amount", "Total", "Valid until", "Payment terms");

    /// <param name="language">de or en; any other value gives German</param>
    public static OfferLabels For(string? language) => language == DocumentLanguages.English ? English : German;
}

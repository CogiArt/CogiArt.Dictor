// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// The languages Pennino writes documents in. Adding a language is one entry in <see cref="All"/>: its code and its printed labels.
/// Profile validation, the model's prompt, the answer check and the settings list all read this list; the guard test
/// <c>DocumentLanguageCatalogGuardTests</c> refuses an entry with a missing label or a code .NET does not know.
/// </summary>
public static class DocumentLanguageCatalog
{
    public static IReadOnlyList<DocumentLanguage> All { get; } =
    [
        new(DocumentLanguages.German, new OfferLabels("Pos.", "Beschreibung", "Menge", "Einheit", "Preis", "Betrag", "Total", "Gültig bis", "Zahlungsbedingungen")),
        new(DocumentLanguages.English, new OfferLabels("No.", "Description", "Quantity", "Unit", "Price", "Amount", "Total", "Valid until", "Payment terms")),
        new("fr", new OfferLabels("Pos.", "Description", "Quantité", "Unité", "Prix", "Montant", "Total", "Valable jusqu'au", "Conditions de paiement")),
        new("it", new OfferLabels("Pos.", "Descrizione", "Quantità", "Unità", "Prezzo", "Importo", "Totale", "Valido fino al", "Condizioni di pagamento")),
    ];

    public static IReadOnlyList<string> Codes { get; } = All.Select(language => language.Code).ToList();

    /// <param name="code">A language code from a request or a model answer</param>
    public static bool IsKnown(string? code) => Codes.Contains(code, StringComparer.Ordinal);

    /// <param name="code">A language code; an unknown or empty code gives the default language</param>
    public static DocumentLanguage For(string? code) =>
        All.FirstOrDefault(language => language.Code == code) ?? All.First(language => language.Code == DocumentLanguages.Default);

    /// <param name="code">A known language code</param>
    /// <returns>The English name the model reads, such as "French"</returns>
    public static string EnglishName(string code) => CultureInfo.GetCultureInfo(code).EnglishName;
}

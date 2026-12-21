// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// How one document is written: its language with the printed labels, and the dates and amounts of the culture made from the
/// document language and the country of the person's address (de + CH gives de-CH).
/// </summary>
/// <param name="Language">The document language with its labels</param>
/// <param name="CultureName">The .NET culture of month names and of the language tag in the file, such as "fr-CH"</param>
/// <param name="DatePattern">The long date without weekday, such as "d. MMMM yyyy"</param>
/// <param name="ExcelDatePattern">The number format code of a date cell, such as "dd.mm.yyyy"</param>
/// <param name="GroupSeparator">The thousands separator of amounts</param>
/// <param name="DecimalSeparator">The decimal separator of amounts</param>
public sealed record DocumentCulture(
    DocumentLanguage Language,
    string CultureName,
    string DatePattern,
    string ExcelDatePattern,
    string GroupSeparator,
    string DecimalSeparator)
{
    public OfferLabels Labels => Language.Labels;
}

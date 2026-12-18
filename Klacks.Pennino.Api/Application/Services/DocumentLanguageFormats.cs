// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// The date and number format of each document language. German is Swiss style: "17. Dezember 2026", "3'600.00" (an ASCII
/// apostrophe, set here because the ICU data of .NET may use another character). English: "17 December 2026", "3,600.00".
/// </summary>
public static class DocumentLanguageFormats
{
    private const string MoneyPattern = "#,##0.00";
    private const string QuantityPattern = "#,##0.##";

    private static readonly DocumentLanguageFormat German = new("de-CH", "d. MMMM yyyy", "'", ".");
    private static readonly DocumentLanguageFormat English = new("en-GB", "d MMMM yyyy", ",", ".");

    /// <param name="language">de or en; any other value gives German</param>
    public static DocumentLanguageFormat For(string? language) => language == DocumentLanguages.English ? English : German;

    /// <param name="amount">A money amount</param>
    /// <param name="language">The document language</param>
    public static string Money(decimal amount, string? language) => amount.ToString(MoneyPattern, Numbers(language));

    /// <param name="quantity">A quantity</param>
    /// <param name="language">The document language</param>
    public static string Quantity(decimal quantity, string? language) => quantity.ToString(QuantityPattern, Numbers(language));

    private static NumberFormatInfo Numbers(string? language)
    {
        var format = For(language);
        return new NumberFormatInfo
        {
            NumberGroupSeparator = format.GroupSeparator,
            NumberDecimalSeparator = format.DecimalSeparator,
            NegativeSign = "-",
        };
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;
using System.Globalization;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// The templates Pennino offers (in code, no template files): a letter, an offer and a note as Word files, a Markdown file and a
/// sheet as an Excel workbook. The
/// model may only answer with one of these keys and must fill the required fields of the one it picks.
/// </summary>
public static class TemplateCatalog
{
    private const string NameKeyFormat = "templates.{0}.name";
    private const string DescriptionKeyFormat = "templates.{0}.description";

    public static IReadOnlyList<TemplateDefinition> All { get; } =
    [
        new(
            TemplateKeys.Letter,
            DraftFormat.Docx,
            "A letter as a Word file. Sender, place, date and signature are printed from the owner's details. Fields: recipient "
            + "(optional, the address block, lines separated by \\n), subject, salutation, closing. The body is the letter text.",
            [TemplateFieldNames.Subject, TemplateFieldNames.Salutation, TemplateFieldNames.Closing],
            [TemplateFieldNames.Recipient],
            true,
            "Brief"),
        new(
            TemplateKeys.Offer,
            DraftFormat.Docx,
            "An offer (quotation) as a Word letter with a positions table. Fields: recipient (optional), subject, salutation, "
            + "closing, positions (array of objects with description, quantity (number), unit (text, e.g. \"Tag\", \"Stk.\"), "
            + "unitPrice (number, without currency)), currency (optional ISO code, default CHF), validUntil (optional text, e.g. "
            + "\"31. Januar 2027\"), paymentTerms (optional text). The body is only the introduction text; Pennino computes line "
            + "totals and the grand total itself and prints the table, so the body must not repeat prices or totals.",
            [TemplateFieldNames.Subject, TemplateFieldNames.Salutation, TemplateFieldNames.Closing, TemplateFieldNames.Positions],
            [TemplateFieldNames.Recipient, TemplateFieldNames.Currency, TemplateFieldNames.ValidUntil, TemplateFieldNames.PaymentTerms],
            false,
            "Offerte"),
        new(
            TemplateKeys.Note,
            DraftFormat.Docx,
            "A note, memo or minutes as a Word file: a title and the body, no address block, no signature. Fields: title.",
            [TemplateFieldNames.Title],
            [],
            true,
            "Notiz"),
        new(
            TemplateKeys.Markdown,
            DraftFormat.Markdown,
            "A Markdown text file (.md), for example a ticket, an issue, a README section or a chat text. Fields: title (short, used "
            + "for the file name). The body is the complete file content in ordinary Markdown.",
            [TemplateFieldNames.Title],
            [],
            true,
            "Text"),
        new(
            TemplateKeys.Sheet,
            DraftFormat.Xlsx,
            "A table as an Excel workbook (.xlsx), for example a cost list, a budget or days per person and month. Fields: title "
            + "(short, used for the file name), sheets (array of 1 to 10 objects with name (tab name, at most 31 characters, none of "
            + "[ ] : * ? / \\), columns (array of objects with header (text), type (one of text, number, integer, currency, percent, "
            + "date, boolean), currency (optional ISO code for a currency column, default CHF), total (optional true: Pennino adds "
            + "a total row with the sum of this column; only number, integer and currency columns)), rows (array of rows; every "
            + "row is an array with exactly one value per column, in column order: a string for text, a JSON number for number, "
            + "integer and currency (no currency sign, no thousands separator), a fraction for percent (0.25 = 25 %), a string "
            + "\"yyyy-MM-dd\" for date, true or false for boolean, null for an empty cell)). Never write formulas and never write "
            + "a total row yourself: Pennino computes totals. A sheet has no body; leave body empty.",
            [TemplateFieldNames.Title, TemplateFieldNames.Sheets],
            [],
            false,
            "Tabelle"),
    ];

    public static IReadOnlyList<TemplateResponse> Responses { get; } =
        All.Select(template => new TemplateResponse(
                template.Key,
                template.Format,
                string.Format(CultureInfo.InvariantCulture, NameKeyFormat, template.Key),
                string.Format(CultureInfo.InvariantCulture, DescriptionKeyFormat, template.Key),
                template.VerbatimAllowed))
            .ToList();

    /// <param name="key">A template key from a request or a model answer</param>
    public static TemplateDefinition? Find(string? key) => All.FirstOrDefault(template => string.Equals(template.Key, key, StringComparison.Ordinal));

    /// <param name="key">A template key from a request</param>
    public static bool IsKnown(string? key) => Find(key) is not null;
}

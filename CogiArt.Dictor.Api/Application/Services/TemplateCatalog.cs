// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Enums;
using System.Globalization;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// The templates Dictor offers (in code, no template files): a letter, an offer and a note as Word files, a Markdown file, a
/// sheet as an Excel workbook and slides as a PowerPoint deck. The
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
            "A letter as a Word file, also a greeting, congratulation, thank-you or invitation on paper or as a card. Sender, place, date and signature are printed automatically from the stored sender details. Fields: recipient "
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
            + "unitPrice (number, without currency)), currency (ISO code, only when the order or the earlier draft names one, else leave it out), validUntil (optional text, e.g. "
            + "\"31. Januar 2027\"), paymentTerms (optional text). The body is only the introduction text; the application computes line "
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
            "A text to copy elsewhere, kept as a Markdown file (.md): an e-mail, a short message, a ticket, an issue, a README section or a chat text. Fields: title (short, used "
            + "for the file name). The body is the complete file content: ordinary Markdown, but plain text for an e-mail or message.",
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
            + "date, boolean), currency (optional ISO code for a currency column, default CHF), total (optional true: the application adds "
            + "a total row with the sum of this column; only number, integer and currency columns)), rows (array of rows; every "
            + "row is an array with exactly one value per column, in column order: a string for text, a JSON number for number, "
            + "integer and currency (no currency sign, no thousands separator), a fraction for percent (0.25 = 25 %), a string "
            + "\"yyyy-MM-dd\" for date, true or false for boolean, null for an empty cell)). Never write formulas and never write "
            + "a total row yourself: the application computes totals. A sheet has no body; leave body empty.",
            [TemplateFieldNames.Title, TemplateFieldNames.Sheets],
            [],
            false,
            "Tabelle"),
        new(
            TemplateKeys.Slides,
            DraftFormat.Pptx,
            "A presentation as a PowerPoint deck (.pptx) with speaker notes; the application designs the slides. Fields: title (deck title, "
            + "at most 80 characters, used for the file name), subtitle (optional, at most 160), slides (array of 1 to 20 objects; "
            + "every slide has layout (one of title, section, bullets, twoColumn, table, closing) and title (at most 80); subtitle "
            + "(at most 160) only on title, section and closing; bullets (array of 1 to 6, each a string or {\"text\", \"level\": 0 "
            + "or 1}, at most 160 characters) only on bullets; left and right (each {\"heading\" (optional, at most 60), \"bullets\" "
            + "(1 to 5, at most 120 characters)}) only on twoColumn; columns (2 to 5 header texts) and rows (1 to 6 arrays with exactly "
            + "one text or null per column, at most 40 characters) only on table; notes (optional speaker notes, plain text, at most "
            + "800 characters) on every slide). A title slide only first, a closing slide only last; without a title slide first "
            + "the application puts one in front from title and subtitle. All texts are plain text without Markdown. Table cells are text: "
            + "write numbers as formatted text, for example \"CHF 1'200\"; the application computes nothing in a deck. A deck has no body; "
            + "leave body empty.",
            [TemplateFieldNames.Title, TemplateFieldNames.Slides],
            [TemplateFieldNames.Subtitle],
            false,
            "Präsentation"),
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

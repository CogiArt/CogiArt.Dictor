// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Applies one function to every text a document prints from the fields of a draft: subject, title, subtitle, recipient, salutation,
/// closing, validity and payment terms, the description and unit of every offer position, the name, column headers, product
/// sources and text cells of every sheet, and title, subtitle, bullets, column headings, table headers and cells and speaker notes of
/// every slide. Currency, language and computed values are left alone. Missing texts stay missing.
/// </summary>
public static class DraftFieldTexts
{
    /// <param name="fields">The fields of a draft</param>
    /// <param name="map">Turns one text into its new form</param>
    public static DraftFields Map(DraftFields fields, Func<string, string> map)
    {
        string? Text(string? text) => text is null ? null : map(text);

        return fields with
        {
            Subject = Text(fields.Subject),
            Title = Text(fields.Title),
            Subtitle = Text(fields.Subtitle),
            Recipient = Text(fields.Recipient),
            Salutation = Text(fields.Salutation),
            Closing = Text(fields.Closing),
            ValidUntil = Text(fields.ValidUntil),
            PaymentTerms = Text(fields.PaymentTerms),
            Positions = fields.Positions?.Select(position => position with
            {
                Description = map(position.Description),
                Unit = map(position.Unit),
            }).ToList(),
            Sheets = fields.Sheets?.Select(sheet => MapSheet(sheet, map)).ToList(),
            Slides = fields.Slides?.Select(slide => MapSlide(slide, map)).ToList(),
        };
    }

    private static SheetPlan MapSheet(SheetPlan sheet, Func<string, string> map) =>
        new(
            map(sheet.Name),
            sheet.Columns.Select(column => column with
            {
                Header = map(column.Header),
                Product = column.Product?.Select(map).ToList(),
            }).ToList(),
            sheet.Rows.Select(row => (IReadOnlyList<SheetCell?>)row.Select(cell => MapCell(cell, map)).ToList()).ToList());

    private static SheetCell? MapCell(SheetCell? cell, Func<string, string> map) =>
        cell?.Text is { } text ? cell with { Text = map(text) } : cell;

    private static SlidePlan MapSlide(SlidePlan slide, Func<string, string> map)
    {
        string? Text(string? text) => text is null ? null : map(text);
        IReadOnlyList<SlideBullet>? Bullets(IReadOnlyList<SlideBullet>? bullets) =>
            bullets?.Select(bullet => bullet with { Text = map(bullet.Text) }).ToList();
        SlideColumn? Column(SlideColumn? column) =>
            column is null ? null : new SlideColumn(Text(column.Heading), Bullets(column.Bullets)!);

        return slide with
        {
            Title = map(slide.Title),
            Subtitle = Text(slide.Subtitle),
            Bullets = Bullets(slide.Bullets),
            Left = Column(slide.Left),
            Right = Column(slide.Right),
            Columns = slide.Columns?.Select(map).ToList(),
            Rows = slide.Rows?.Select(row => (IReadOnlyList<string?>)row.Select(Text).ToList()).ToList(),
            Notes = Text(slide.Notes),
        };
    }
}

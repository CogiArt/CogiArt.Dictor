// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Orders;

namespace CogiArt.Dictor.Api.Application.Confirm;

/// <summary>
/// Everything a draft holds as plain text for the confirmation: what stands in no line here, the person would release without having
/// seen it. Rows of an offer, a sheet or a table become one line each, and a sheet ends with the totals its file has. Numbers are written
/// plainly, an amount of money with at least two decimals, a percentage as it is read, a date cell in the form of the language.
/// </summary>
public static class DraftContentText
{
    private const string CellSeparator = " | ";
    private const string ProductSign = " × ";
    private const string SumSign = "Σ";
    private const string EmptyCell = "–";
    private const string Bullet = "• ";
    private const string Indent = "   ";
    private const string NumberPattern = "0.############################";
    private const string AmountPattern = "0.00##########################";
    private const string PercentSign = " %";
    private const decimal PercentFactor = 100m;
    private const int FirstNumber = 1;
    private const string StoredDayFormat = "yyyy-MM-dd";

    /// <param name="draft">The draft</param>
    /// <param name="fields">Its stored fields</param>
    /// <param name="texts">The language of the page; null gives English</param>
    public static string Of(Draft draft, DraftFields fields, ConfirmTexts? texts = null)
    {
        var language = texts ?? ConfirmTexts.Of(null);
        string?[] parts =
        [
            fields.Title == draft.Subject ? null : fields.Title,
            fields.Subtitle,
            fields.Salutation,
            draft.Body,
            OfferOf(fields),
            fields.ValidUntil,
            fields.PaymentTerms,
            fields.Closing,
            .. (fields.Sheets ?? []).Select(sheet => SheetOf(sheet, language)),
            .. (fields.Slides ?? []).Select(SlideOf),
        ];
        return string.Join("\n\n", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    private static string? OfferOf(DraftFields fields)
    {
        if (fields.Positions is not { Count: > 0 } positions)
        {
            return null;
        }

        var currency = string.IsNullOrEmpty(fields.Currency) ? OfferLimits.DefaultCurrency : fields.Currency;
        var lines = positions.Select((position, index) => Line(
            Number(index + FirstNumber),
            position.Description,
            $"{Number(position.Quantity)} {position.Unit}{ProductSign}{Amount(position.UnitPrice)}",
            $"{currency} {Amount(OfferCalculator.LineTotal(position.Quantity, position.UnitPrice))}"));
        var total = positions.Sum(position => OfferCalculator.LineTotal(position.Quantity, position.UnitPrice));
        return Lines([.. lines, $"{SumSign} {currency} {Amount(total)}"]);
    }

    private static string SheetOf(SheetPlan sheet, ConfirmTexts texts) =>
        Lines(
        [
            sheet.Name,
            Line([.. sheet.Columns.Select(HeaderOf)]),
            .. sheet.Rows.Select(row => Line([.. row.Select((cell, index) => CellOf(cell, sheet.Columns[index], texts))])),
            .. TotalsOf(sheet),
        ]);

    private static IEnumerable<string> TotalsOf(SheetPlan sheet) =>
        SheetCalculator.HasTotalRow(sheet)
            ? sheet.Columns.Select((column, index) => column.Total ? TotalOf(column, SheetCalculator.ColumnTotal(sheet, index)) : null).OfType<string>()
            : [];

    private static string TotalOf(SheetColumn column, decimal total) =>
        column.Type == SheetColumnType.Currency
            ? $"{SumSign} {column.Header}: {column.Currency ?? OfferLimits.DefaultCurrency} {Amount(total)}"
            : $"{SumSign} {column.Header}: {Number(total)}";

    private static string HeaderOf(SheetColumn column)
    {
        string?[] notes = [column.Currency, column.Product is { } product ? string.Join(ProductSign, product) : null];
        var said = string.Join(", ", notes.Where(note => !string.IsNullOrEmpty(note)));
        return said.Length == 0 ? column.Header : $"{column.Header} ({said})";
    }

    private static string CellOf(SheetCell? cell, SheetColumn column, ConfirmTexts texts) =>
        cell switch
        {
            { Text: { } text } => column.Type == SheetColumnType.Date ? Day(text, texts) : text,
            { Number: { } number } => column.Type switch
            {
                SheetColumnType.Percent => Number(number * PercentFactor) + PercentSign,
                SheetColumnType.Currency => Amount(number),
                _ => Number(number),
            },
            { Flag: { } flag } => flag ? "✓" : "✗",
            _ => EmptyCell,
        };

    private static string Day(string stored, ConfirmTexts texts) =>
        DateOnly.TryParseExact(stored, StoredDayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day.ToString(texts.DayFormat, CultureInfo.GetCultureInfo(texts.Culture))
            : stored;

    private static string SlideOf(SlidePlan slide, int index) =>
        Lines(
        [
            $"{index + FirstNumber}. {slide.Title}",
            slide.Subtitle,
            .. BulletsOf(slide.Bullets),
            slide.Left?.Heading,
            .. BulletsOf(slide.Left?.Bullets),
            slide.Right?.Heading,
            .. BulletsOf(slide.Right?.Bullets),
            slide.Columns is { } columns ? Line([.. columns]) : null,
            .. (slide.Rows ?? []).Select(row => Line([.. row.Select(cell => cell ?? EmptyCell)])),
            slide.Notes is { } notes ? $"({notes})" : null,
        ]);

    private static IEnumerable<string> BulletsOf(IReadOnlyList<SlideBullet>? bullets) =>
        (bullets ?? []).Select(bullet => string.Concat(Enumerable.Repeat(Indent, bullet.Level)) + Bullet + bullet.Text);

    private static string Line(params string[] cells) => string.Join(CellSeparator, cells);

    private static string Lines(IEnumerable<string?> lines) => string.Join('\n', lines.Where(line => !string.IsNullOrWhiteSpace(line)));

    private static string Amount(decimal value) => value.ToString(AmountPattern, CultureInfo.InvariantCulture);

    private static string Number(decimal value) => value.ToString(NumberPattern, CultureInfo.InvariantCulture);
}

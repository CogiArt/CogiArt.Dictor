// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// The width of every column from its content: the longest shown line of the header, the cells and the total (numbers as formatted, a currency
/// with its code, a date as ten characters) plus padding, at least <see cref="MinWidth"/> and at most <see cref="MaxWidth"/>
/// characters, so one long text does not make the sheet unreadable.
/// </summary>
internal static class ExcelColumnWidths
{
    internal const double MinWidth = 8;
    internal const double MaxWidth = 60;

    private const double Padding = 2;
    private const int DateLength = 10;
    private const int BooleanLength = 5;
    private const int CurrencyCodeLength = 4;
    private const int PercentLength = 7;
    private const char LineFeed = '\n';

    /// <param name="sheet">A checked sheet</param>
    /// <param name="culture">The culture of the document (number format)</param>
    internal static IReadOnlyList<double> Of(SheetPlan sheet, DocumentCulture culture) =>
        sheet.Columns
            .Select((column, index) => Math.Clamp(
                Math.Max(
                    Math.Max(LongestLine(column.Header), sheet.Rows.Select(row => Length(row[index], column, culture)).DefaultIfEmpty(0).Max()),
                    column.Total ? Length(SheetCell.OfNumber(SheetCalculator.ColumnTotal(sheet, index)), column, culture) : 0)
                + Padding,
                MinWidth,
                MaxWidth))
            .ToList();

    private static int Length(SheetCell? cell, SheetColumn column, DocumentCulture culture)
    {
        if (cell is null)
        {
            return 0;
        }

        return column.Type switch
        {
            SheetColumnType.Text => LongestLine(cell.Text ?? string.Empty),
            SheetColumnType.Date => DateLength,
            SheetColumnType.Boolean => BooleanLength,
            SheetColumnType.Percent => PercentLength,
            SheetColumnType.Currency => DocumentCultures.Money(cell.Number ?? 0m, culture).Length + CurrencyCodeLength,
            _ => DocumentCultures.Quantity(cell.Number ?? 0m, culture).Length,
        };
    }

    private static int LongestLine(string text) => text.Split(LineFeed).Max(line => line.Length);
}

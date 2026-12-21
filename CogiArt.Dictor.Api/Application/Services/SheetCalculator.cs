// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Constants;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Computes the numbers of a sheet on the server: the cells of a product column (the product of two source columns of the same row,
/// rounded to <see cref="SheetLimits.ProductDecimals"/> decimals half away from zero, like Excel's <c>ROUND</c>) and the totals (the
/// sum of the numbers of one column, empty cells left out). The workbook stores these values as the cached results of its formulas,
/// so a viewer that does not recalculate shows the same numbers. Model arithmetic is never used.
/// </summary>
public static class SheetCalculator
{
    /// <param name="sheet">A checked sheet</param>
    /// <param name="columnIndex">The zero-based index of a number, integer or currency column</param>
    public static decimal ColumnTotal(SheetPlan sheet, int columnIndex) =>
        sheet.Rows.Sum(row => row[columnIndex]?.Number ?? 0m);

    /// <param name="sheet">A checked sheet</param>
    public static bool HasTotalRow(SheetPlan sheet) => sheet.Rows.Count > 0 && sheet.Columns.Any(column => column.Total);

    /// <param name="left">The value of the first source column</param>
    /// <param name="right">The value of the second source column</param>
    /// <returns>The rounded product, or null when it is larger than <see cref="SheetLimits.MaxAbsoluteNumber"/></returns>
    public static decimal? Product(decimal left, decimal right)
    {
        var leftSize = Math.Abs(left);
        if (leftSize > decimal.One && Math.Abs(right) > SheetLimits.MaxAbsoluteNumber / leftSize)
        {
            return null;
        }

        var product = Math.Round(left * right, SheetLimits.ProductDecimals, MidpointRounding.AwayFromZero);
        return Math.Abs(product) > SheetLimits.MaxAbsoluteNumber ? null : product;
    }

    /// <param name="sheet">A checked sheet</param>
    /// <param name="column">A product column of the sheet</param>
    /// <returns>The zero-based indexes of the two source columns</returns>
    public static (int Left, int Right) ProductSources(SheetPlan sheet, SheetColumn column) =>
        (IndexOf(sheet.Columns, column.Product![0]), IndexOf(sheet.Columns, column.Product[1]));

    internal static int IndexOf(IReadOnlyList<SheetColumn> columns, string header)
    {
        for (var index = 0; index < columns.Count; index++)
        {
            if (string.Equals(columns[index].Header, header, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Computes the totals of a sheet on the server: the sum of the numbers of one column, empty cells left out. The workbook stores
/// this value as the cached result of its <c>SUM</c> formula, so a viewer that does not recalculate shows the same number.
/// </summary>
public static class SheetCalculator
{
    /// <param name="sheet">A checked sheet</param>
    /// <param name="columnIndex">The zero-based index of a number, integer or currency column</param>
    public static decimal ColumnTotal(SheetPlan sheet, int columnIndex) =>
        sheet.Rows.Sum(row => row[columnIndex]?.Number ?? 0m);

    /// <param name="sheet">A checked sheet</param>
    public static bool HasTotalRow(SheetPlan sheet) => sheet.Rows.Count > 0 && sheet.Columns.Any(column => column.Total);
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Text;

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// A1-style cell references: the column letters of a zero-based column index (0 = A, 26 = AA) and a cell or range reference with a
/// one-based row number.
/// </summary>
internal static class ExcelCellReference
{
    private const int LetterCount = 26;
    private const char FirstLetter = 'A';
    private const char RangeSeparator = ':';
    private const char Absolute = '$';

    /// <param name="columnIndex">The zero-based column index</param>
    internal static string Column(int columnIndex)
    {
        var letters = new StringBuilder();
        for (var number = columnIndex + 1; number > 0; number = (number - 1) / LetterCount)
        {
            letters.Insert(0, (char)(FirstLetter + ((number - 1) % LetterCount)));
        }

        return letters.ToString();
    }

    /// <param name="columnIndex">The zero-based column index</param>
    /// <param name="rowNumber">The one-based row number</param>
    internal static string Cell(int columnIndex, int rowNumber) => Column(columnIndex) + rowNumber.ToString(CultureInfo.InvariantCulture);

    /// <param name="firstColumn">The zero-based index of the first column</param>
    /// <param name="firstRow">The one-based first row</param>
    /// <param name="lastColumn">The zero-based index of the last column</param>
    /// <param name="lastRow">The one-based last row</param>
    internal static string Range(int firstColumn, int firstRow, int lastColumn, int lastRow) =>
        Cell(firstColumn, firstRow) + RangeSeparator + Cell(lastColumn, lastRow);

    /// <param name="firstColumn">The zero-based index of the first column</param>
    /// <param name="firstRow">The one-based first row</param>
    /// <param name="lastColumn">The zero-based index of the last column</param>
    /// <param name="lastRow">The one-based last row</param>
    internal static string AbsoluteRange(int firstColumn, int firstRow, int lastColumn, int lastRow) =>
        AbsoluteCell(firstColumn, firstRow) + RangeSeparator + AbsoluteCell(lastColumn, lastRow);

    private static string AbsoluteCell(int columnIndex, int rowNumber) =>
        Absolute + Column(columnIndex) + Absolute + rowNumber.ToString(CultureInfo.InvariantCulture);
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Domain.Constants;

/// <summary>
/// Limits of an Excel draft: sheets per workbook, columns and rows per sheet, the length of a cell text, a header and a sheet name
/// (Excel allows <see cref="SheetNameMaxLength"/> characters), the largest number (Excel keeps 15 significant digits) and the date
/// range (Excel's serial dates are only unambiguous from 1 March 1900 on). A computed column multiplies exactly
/// <see cref="ProductSourceCount"/> columns and rounds to <see cref="ProductDecimals"/> decimals.
/// </summary>
public static class SheetLimits
{
    public const int MaxSheets = 10;
    public const int MaxColumns = 50;
    public const int MaxRows = 2000;
    public const int CellTextMaxLength = 1000;
    public const int HeaderMaxLength = 200;
    public const int SheetNameMaxLength = 31;
    public const decimal MaxAbsoluteNumber = 1_000_000_000_000_000m;
    public const int ProductSourceCount = 2;
    public const int ProductDecimals = 2;

    public static readonly DateOnly EarliestDate = new(1900, 3, 1);
    public static readonly DateOnly LatestDate = new(9999, 12, 31);
}

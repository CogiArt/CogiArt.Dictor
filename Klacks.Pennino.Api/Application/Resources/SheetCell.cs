// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json.Serialization;
using Klacks.Pennino.Api.Application.Services;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// One checked, non-empty cell of a sheet. Exactly one value is set: <see cref="Text"/> for text and date columns (a date as ISO
/// <c>yyyy-MM-dd</c>), <see cref="Number"/> for number, integer, currency and percent columns (a percent as a fraction, 0.25 = 25 %),
/// <see cref="Flag"/> for boolean columns. In JSON a cell is the plain value (string, number or true/false), so a stored sheet reads
/// exactly like the model's answer; an empty cell is <c>null</c> in the row.
/// </summary>
[JsonConverter(typeof(SheetCellJsonConverter))]
public sealed record SheetCell(string? Text, decimal? Number, bool? Flag)
{
    public static SheetCell OfText(string text) => new(text, null, null);

    public static SheetCell OfNumber(decimal number) => new(null, number, null);

    public static SheetCell OfFlag(bool flag) => new(null, null, flag);
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json.Serialization;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// One checked column of a sheet.
/// </summary>
/// <param name="Header">The text of the header cell</param>
/// <param name="Type">What every cell of the column holds</param>
/// <param name="Currency">The ISO code of a currency column (default CHF); null for every other type</param>
/// <param name="Total">True when the server adds this column's sum to a total row (only number, integer and currency columns)</param>
/// <param name="Product">The headers of the two columns whose product the server writes into every cell of this column (for example
/// quantity × unit price, rounded to two decimals); null for a column the model fills</param>
public sealed record SheetColumn(
    string Header,
    [property: JsonConverter(typeof(SheetColumnTypeJsonConverter))] SheetColumnType Type,
    string? Currency,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool Total,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? Product = null);

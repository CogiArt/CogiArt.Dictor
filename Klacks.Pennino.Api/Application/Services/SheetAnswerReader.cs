// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Text.Json;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Checks the <c>sheets</c> field of an Excel answer strictly: typed columns, one JSON value per column in every row matching the
/// column type or <c>null</c>, the limits of <see cref="SheetLimits"/> and Excel's sheet-name rules. The model never writes a formula:
/// a column may only ask for a total (<c>"total": true</c>) or be a product column (<c>"product": ["Menge", "Preis"]</c>, the headers
/// of two number, integer or currency columns), both computed by the server with <see cref="SheetCalculator"/>; any text, also one that
/// looks like a formula (<c>=</c>, <c>+</c>, <c>-</c>, <c>@</c>), stays text. In a row where both sources have a value, the product cell
/// gets the server's value and whatever the model sent there is ignored (only counted); in a row where a source is empty, the product
/// cell must be <c>null</c> and stays empty. Unknown keys are dropped. A violation throws <see cref="FormatException"/> with an English
/// message for the model's retry.
/// </summary>
public static class SheetAnswerReader
{
    private const string IsoDateFormat = "yyyy-MM-dd";
    private const string ReservedSheetName = "History";
    private const char Apostrophe = '\'';

    private static readonly char[] ForbiddenNameCharacters = ['[', ']', ':', '*', '?', '/', '\\'];

    private static readonly IReadOnlyDictionary<string, SheetColumnType> ColumnTypes = Enum.GetValues<SheetColumnType>()
        .ToDictionary(type => JsonNamingPolicy.CamelCase.ConvertName(type.ToString()), type => type, StringComparer.Ordinal);

    /// <param name="fields">The <c>fields</c> object of the answer</param>
    /// <param name="ignoredComputedValues">How many values the model sent into product cells that the server computed</param>
    /// <returns>The checked sheets, or null when the answer has none</returns>
    public static IReadOnlyList<SheetPlan>? Read(JsonElement fields, out int ignoredComputedValues)
    {
        ignoredComputedValues = 0;
        if (fields.ValueKind != JsonValueKind.Object
            || !fields.TryGetProperty(TemplateFieldNames.Sheets, out var array)
            || array.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (array.ValueKind != JsonValueKind.Array || array.GetArrayLength() > SheetLimits.MaxSheets)
        {
            throw new FormatException($"\"sheets\" must be an array of at most {SheetLimits.MaxSheets} objects.");
        }

        var sheets = new List<SheetPlan>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                throw new FormatException("Every entry of \"sheets\" must be a JSON object.");
            }

            var sheet = ReadSheet(item, ref ignoredComputedValues);
            if (!names.Add(sheet.Name))
            {
                throw new FormatException($"The sheet name \"{sheet.Name}\" is used twice. Every sheet needs its own name.");
            }

            sheets.Add(sheet);
        }

        return sheets;
    }

    private static SheetPlan ReadSheet(JsonElement item, ref int ignoredComputedValues)
    {
        var name = PlanAnswerParser.RequiredString(item, TemplateFieldNames.SheetName, SheetLimits.SheetNameMaxLength);
        CheckSheetName(name);

        if (!item.TryGetProperty(TemplateFieldNames.SheetColumns, out var columnArray)
            || columnArray.ValueKind != JsonValueKind.Array
            || columnArray.GetArrayLength() == 0
            || columnArray.GetArrayLength() > SheetLimits.MaxColumns)
        {
            throw new FormatException($"Every sheet needs \"columns\": an array of 1 to {SheetLimits.MaxColumns} objects.");
        }

        var columns = columnArray.EnumerateArray().Select(ReadColumn).ToList();
        var products = ProductsOf(columns);
        var rows = new List<IReadOnlyList<SheetCell?>>();
        if (item.TryGetProperty(TemplateFieldNames.SheetRows, out var rowArray) && rowArray.ValueKind != JsonValueKind.Null)
        {
            if (rowArray.ValueKind != JsonValueKind.Array || rowArray.GetArrayLength() > SheetLimits.MaxRows)
            {
                throw new FormatException($"\"rows\" must be an array of at most {SheetLimits.MaxRows} rows.");
            }

            foreach (var row in rowArray.EnumerateArray())
            {
                rows.Add(ReadRow(row, columns, products, rows.Count + 1, ref ignoredComputedValues));
            }
        }

        return new SheetPlan(name, columns, rows);
    }

    private static void CheckSheetName(string name)
    {
        if (name.IndexOfAny(ForbiddenNameCharacters) >= 0
            || name.StartsWith(Apostrophe)
            || name.EndsWith(Apostrophe)
            || name.Any(char.IsControl)
            || string.Equals(name, ReservedSheetName, StringComparison.OrdinalIgnoreCase))
        {
            throw new FormatException(
                $"The sheet name \"{name}\" is not allowed: no [ ] : * ? / \\, no apostrophe at the start or end, not \"{ReservedSheetName}\".");
        }
    }

    private static SheetColumn ReadColumn(JsonElement item)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException("Every entry of \"columns\" must be a JSON object.");
        }

        var header = PlanAnswerParser.RequiredString(item, TemplateFieldNames.ColumnHeader, SheetLimits.HeaderMaxLength);
        var typeName = PlanAnswerParser.OptionalString(item, TemplateFieldNames.ColumnType, SheetLimits.HeaderMaxLength);
        if (typeName is null || !ColumnTypes.TryGetValue(typeName, out var type))
        {
            throw new FormatException(
                $"The column \"{header}\" needs \"type\", one of: {string.Join(", ", ColumnTypes.Keys)}.");
        }

        var total = false;
        if (item.TryGetProperty(TemplateFieldNames.ColumnTotal, out var totalValue) && totalValue.ValueKind != JsonValueKind.Null)
        {
            if (totalValue.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            {
                throw new FormatException($"\"total\" of the column \"{header}\" must be true or false.");
            }

            total = totalValue.GetBoolean();
        }

        if (total && type is not (SheetColumnType.Number or SheetColumnType.Integer or SheetColumnType.Currency))
        {
            throw new FormatException($"The column \"{header}\" cannot have a total: only number, integer and currency columns can.");
        }

        var currency = type == SheetColumnType.Currency
            ? PlanAnswerParser.ReadCurrency(PlanAnswerParser.OptionalString(item, TemplateFieldNames.ColumnCurrency, OrderLimits.FieldMaxLength))
            : null;
        return new SheetColumn(header, type, currency, total, ReadProduct(item, header, type));
    }

    private static List<string>? ReadProduct(JsonElement item, string header, SheetColumnType type)
    {
        if (!item.TryGetProperty(TemplateFieldNames.ColumnProduct, out var product) || product.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (product.ValueKind != JsonValueKind.Array
            || product.GetArrayLength() != SheetLimits.ProductSourceCount
            || product.EnumerateArray().Any(source => source.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(source.GetString())))
        {
            throw new FormatException(
                $"\"product\" of the column \"{header}\" must be an array of the headers of exactly {SheetLimits.ProductSourceCount} columns, for example [\"Menge\", \"Preis\"].");
        }

        if (type is not (SheetColumnType.Number or SheetColumnType.Currency))
        {
            throw new FormatException($"The product column \"{header}\" must have the type number or currency.");
        }

        return product.EnumerateArray().Select(source => source.GetString()!.Trim()).ToList();
    }

    private static List<int> ProductsOf(IReadOnlyList<SheetColumn> columns)
    {
        var products = new List<int>();
        for (var index = 0; index < columns.Count; index++)
        {
            if (columns[index].Product is not { } sources)
            {
                continue;
            }

            foreach (var source in sources)
            {
                var matches = columns.Count(column => string.Equals(column.Header, source, StringComparison.Ordinal));
                var found = SheetCalculator.IndexOf(columns, source);
                if (matches != 1
                    || found == index
                    || columns[found].Product is not null
                    || columns[found].Type is not (SheetColumnType.Number or SheetColumnType.Integer or SheetColumnType.Currency))
                {
                    throw new FormatException(
                        $"The product column \"{columns[index].Header}\" needs the headers of two other columns of type number, integer or currency, each header used by exactly one column and not itself a product column.");
                }
            }

            products.Add(index);
        }

        return products;
    }

    private static List<SheetCell?> ReadRow(
        JsonElement row, IReadOnlyList<SheetColumn> columns, IReadOnlyList<int> products, int rowNumber, ref int ignoredComputedValues)
    {
        if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() != columns.Count)
        {
            throw new FormatException(
                $"Row {rowNumber} must be an array of exactly {columns.Count} values, one per column (null for an empty cell).");
        }

        var cells = new List<SheetCell?>(columns.Count);
        var sent = new bool[columns.Count];
        var index = 0;
        foreach (var value in row.EnumerateArray())
        {
            sent[index] = value.ValueKind != JsonValueKind.Null;
            cells.Add(columns[index].Product is null ? ReadCell(value, columns[index], rowNumber) : null);
            index++;
        }

        foreach (var product in products)
        {
            var column = columns[product];
            var left = cells[SheetCalculator.IndexOf(columns, column.Product![0])]?.Number;
            var right = cells[SheetCalculator.IndexOf(columns, column.Product[1])]?.Number;
            if (left is null || right is null)
            {
                if (sent[product])
                {
                    throw new FormatException(
                        $"Row {rowNumber}, column \"{column.Header}\" is computed by the application from \"{column.Product[0]}\" × \"{column.Product[1]}\": give both values (for a fixed amount quantity 1 and the amount as price) or leave all three null.");
                }

                continue;
            }

            cells[product] = SheetCell.OfNumber(SheetCalculator.Product(left.Value, right.Value)
                ?? throw new FormatException(
                    $"Row {rowNumber}, column \"{column.Header}\": the product is larger than {SheetLimits.MaxAbsoluteNumber}."));
            if (sent[product])
            {
                ignoredComputedValues++;
            }
        }

        return cells;
    }

    private static SheetCell? ReadCell(JsonElement value, SheetColumn column, int rowNumber)
    {
        if (value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        var where = $"Row {rowNumber}, column \"{column.Header}\"";
        return column.Type switch
        {
            SheetColumnType.Text => SheetCell.OfText(Text(value, where)),
            SheetColumnType.Date => SheetCell.OfText(Date(value, where)),
            SheetColumnType.Boolean => value.ValueKind is JsonValueKind.True or JsonValueKind.False
                ? SheetCell.OfFlag(value.GetBoolean())
                : throw new FormatException($"{where} must be true, false or null."),
            SheetColumnType.Integer => SheetCell.OfNumber(Integer(value, where)),
            _ => SheetCell.OfNumber(Number(value, where)),
        };
    }

    private static string Text(JsonElement value, string where)
    {
        if (value.ValueKind != JsonValueKind.String)
        {
            throw new FormatException($"{where} must be a string or null.");
        }

        var text = SafeText.Clean(value.GetString()!);
        if (text.Length > SheetLimits.CellTextMaxLength)
        {
            throw new FormatException($"{where} is longer than {SheetLimits.CellTextMaxLength} characters.");
        }

        return text;
    }

    private static string Date(JsonElement value, string where)
    {
        if (value.ValueKind != JsonValueKind.String
            || !DateOnly.TryParseExact(value.GetString(), IsoDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            || date < SheetLimits.EarliestDate
            || date > SheetLimits.LatestDate)
        {
            throw new FormatException($"{where} must be a date as \"yyyy-MM-dd\" (from 1900-03-01) or null.");
        }

        return date.ToString(IsoDateFormat, CultureInfo.InvariantCulture);
    }

    private static decimal Number(JsonElement value, string where)
    {
        if (value.ValueKind != JsonValueKind.Number
            || !value.TryGetDecimal(out var number)
            || Math.Abs(number) > SheetLimits.MaxAbsoluteNumber)
        {
            throw new FormatException(
                $"{where} must be a JSON number (no text, no currency sign, no formula) up to {SheetLimits.MaxAbsoluteNumber}, or null.");
        }

        return number;
    }

    private static decimal Integer(JsonElement value, string where)
    {
        var number = Number(value, where);
        if (number != decimal.Truncate(number))
        {
            throw new FormatException($"{where} must be a whole number.");
        }

        return decimal.Truncate(number);
    }
}

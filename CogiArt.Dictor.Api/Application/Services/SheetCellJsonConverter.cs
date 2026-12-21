// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using System.Text.Json.Serialization;
using CogiArt.Dictor.Api.Application.Resources;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Writes a <see cref="SheetCell"/> as its plain JSON value (string, number or true/false) and reads it back the same way.
/// </summary>
public sealed class SheetCellJsonConverter : JsonConverter<SheetCell>
{
    public override SheetCell Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.TokenType switch
    {
        JsonTokenType.String => SheetCell.OfText(reader.GetString()!),
        JsonTokenType.Number => SheetCell.OfNumber(reader.GetDecimal()),
        JsonTokenType.True => SheetCell.OfFlag(true),
        JsonTokenType.False => SheetCell.OfFlag(false),
        _ => throw new JsonException("A sheet cell must be a string, a number or true/false."),
    };

    public override void Write(Utf8JsonWriter writer, SheetCell value, JsonSerializerOptions options)
    {
        if (value.Text is { } text)
        {
            writer.WriteStringValue(text);
        }
        else if (value.Number is { } number)
        {
            writer.WriteNumberValue(number);
        }
        else if (value.Flag is { } flag)
        {
            writer.WriteBooleanValue(flag);
        }
        else
        {
            writer.WriteNullValue();
        }
    }
}

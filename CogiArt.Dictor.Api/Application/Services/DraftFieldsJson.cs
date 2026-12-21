// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using System.Text.Json.Serialization;
using CogiArt.Dictor.Api.Application.Resources;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Stores and reads the fields of a draft as JSON (camelCase, missing values left out).
/// </summary>
public static class DraftFieldsJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string Write(DraftFields fields) => JsonSerializer.Serialize(fields, Options);

    /// <param name="json">The stored JSON; empty gives empty fields</param>
    public static DraftFields Read(string json) =>
        string.IsNullOrWhiteSpace(json) ? new DraftFields() : JsonSerializer.Deserialize<DraftFields>(json, Options) ?? new DraftFields();
}

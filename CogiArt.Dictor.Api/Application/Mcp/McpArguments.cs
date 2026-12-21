// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;

namespace CogiArt.Dictor.Api.Application.Mcp;

/// <summary>
/// Reads the arguments of an MCP tool call strictly: only the names the tool knows, each with the JSON kind of its schema. Every read
/// answers false for a wrong kind, a missing required value or a value out of its range; the caller then refuses the call with
/// <see cref="McpErrorCodes.InvalidInput"/>.
/// </summary>
/// <param name="values">The arguments the tool sent; null means none</param>
public sealed class McpArguments(IReadOnlyDictionary<string, JsonElement>? values)
{
    private readonly IReadOnlyDictionary<string, JsonElement> _values = values ?? new Dictionary<string, JsonElement>();

    /// <param name="known">The argument names of the tool</param>
    public bool HasOnly(params string[] known) => _values.Keys.All(key => known.Contains(key, StringComparer.Ordinal));

    /// <param name="name">The argument name</param>
    /// <param name="required">True when the argument must be present</param>
    /// <param name="maxLength">The longest allowed string</param>
    /// <param name="value">The string; null when it is absent</param>
    public bool TryString(string name, bool required, int maxLength, out string? value)
    {
        value = null;
        if (!_values.TryGetValue(name, out var element) || element.ValueKind == JsonValueKind.Null)
        {
            return !required;
        }

        if (element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = element.GetString()!;
        return value.Length <= maxLength;
    }

    /// <param name="name">The argument name</param>
    /// <param name="value">The value; false when absent</param>
    public bool TryBool(string name, out bool value)
    {
        value = false;
        if (!_values.TryGetValue(name, out var element) || element.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        if (element.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            return false;
        }

        value = element.GetBoolean();
        return true;
    }

    /// <param name="name">The argument name</param>
    /// <param name="required">True when the argument must be present</param>
    /// <param name="value">The id; null when absent</param>
    public bool TryGuid(string name, bool required, out Guid? value)
    {
        value = null;
        if (!TryString(name, required, int.MaxValue, out var text))
        {
            return false;
        }

        if (text is null)
        {
            return true;
        }

        if (!Guid.TryParse(text, out var id))
        {
            return false;
        }

        value = id;
        return true;
    }

    /// <param name="name">The argument name</param>
    /// <param name="fallback">The value when absent</param>
    /// <param name="min">The smallest allowed value</param>
    /// <param name="max">The largest allowed value</param>
    /// <param name="value">The value</param>
    public bool TryInt(string name, int fallback, int min, int max, out int value)
    {
        value = fallback;
        if (!_values.TryGetValue(name, out var element) || element.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        return element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out value) && value >= min && value <= max;
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Klacks.Pennino.Api.Infrastructure.Llm.Providers.Shared;

public class OpenAIMessage
{
    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;

    /// <summary>
    /// A plain string when sent; read back as a string or as a JSON element (some endpoints answer an array of content blocks).
    /// </summary>
    [JsonPropertyName("content")]
    public object? Content { get; set; } = string.Empty;

    /// <summary>
    /// Reasoning / chain-of-thought channel of reasoning models. It is never the answer, not even when <see cref="Content"/> is empty.
    /// </summary>
    [JsonPropertyName("reasoning_content")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ReasoningContent { get; set; }

    /// <summary>Reads <see cref="Content"/> as a flat string, whether it is a string or a JSON element.</summary>
    public string GetContentString() =>
        Content switch
        {
            string text => text,
            JsonElement { ValueKind: JsonValueKind.String } element => element.GetString() ?? string.Empty,
            JsonElement { ValueKind: JsonValueKind.Null } => string.Empty,
            JsonElement element => element.GetRawText(),
            null => string.Empty,
            _ => Content.ToString() ?? string.Empty,
        };
}

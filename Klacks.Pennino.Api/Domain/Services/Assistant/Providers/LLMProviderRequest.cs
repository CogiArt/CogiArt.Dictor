// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Domain.Services.Assistant.Providers;

/// <summary>
/// One non-streaming model call without tools: a system prompt and one user message.
/// </summary>
public class LLMProviderRequest
{
    public string Message { get; set; } = string.Empty;

    public string SystemPrompt { get; set; } = string.Empty;

    public string ModelId { get; set; } = string.Empty;

    public double Temperature { get; set; } = LLMModelDefaults.DefaultTemperature;

    public int MaxTokens { get; set; } = LLMModelDefaults.DefaultRequestMaxTokens;

    public override string ToString() => $"{nameof(LLMProviderRequest)} {ModelId}";
}

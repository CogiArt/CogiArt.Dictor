// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The answer of <c>GET</c> and <c>PUT api/settings/llm</c>. The key itself is never part of it, only whether one is stored.
/// </summary>
/// <param name="Configured">True when a model is configured</param>
/// <param name="ProviderKind">Always <c>openAiCompatible</c></param>
/// <param name="Preset">The preset the setting came from (deepseek, openai, local or custom); null when not configured</param>
/// <param name="BaseUrl">The base URL; null when not configured</param>
/// <param name="ModelName">The model name; null when not configured</param>
/// <param name="HasKey">True when an API key is stored</param>
/// <param name="Presets">The suggested endpoints</param>
public sealed record LlmSettingsResponse(
    bool Configured,
    string ProviderKind,
    string? Preset,
    string? BaseUrl,
    string? ModelName,
    bool HasKey,
    IReadOnlyList<LlmPresetResponse> Presets);

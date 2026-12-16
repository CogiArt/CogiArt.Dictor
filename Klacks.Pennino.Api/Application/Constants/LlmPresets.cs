// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;

namespace Klacks.Pennino.Api.Application.Constants;

/// <summary>
/// The suggested endpoints of the model settings: DeepSeek, OpenAI and a local OpenAI-compatible server (Ollama's default address).
/// A local model is essential for the owner, so local and private addresses are always allowed. <see cref="Custom"/> marks an
/// endpoint the owner typed himself.
/// </summary>
public static class LlmPresets
{
    public const string ProviderKind = "openAiCompatible";
    public const string DeepSeek = "deepseek";
    public const string OpenAi = "openai";
    public const string Local = "local";
    public const string Custom = "custom";

    public static IReadOnlyList<LlmPresetResponse> All { get; } =
    [
        new(DeepSeek, "settings.llm.presets.deepseek", "https://api.deepseek.com/", "deepseek-chat", true),
        new(OpenAi, "settings.llm.presets.openai", "https://api.openai.com/v1/", "gpt-4.1-mini", true),
        new(Local, "settings.llm.presets.local", "http://127.0.0.1:11434/v1/", "llama3.1", false),
    ];

    /// <param name="key">A preset key from a request</param>
    public static bool IsKnown(string key) =>
        key == Custom || All.Any(preset => string.Equals(preset.Key, key, StringComparison.Ordinal));
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// A suggested endpoint for the model settings; the UI fills base URL and model name from it.
/// </summary>
/// <param name="Key">deepseek, openai or local</param>
/// <param name="NameKey">The i18n key of its name</param>
/// <param name="BaseUrl">The OpenAI-compatible base URL</param>
/// <param name="ModelName">A suggested model name</param>
/// <param name="RequiresKey">False for a local model, which usually needs no key</param>
public sealed record LlmPresetResponse(string Key, string NameKey, string BaseUrl, string ModelName, bool RequiresKey);

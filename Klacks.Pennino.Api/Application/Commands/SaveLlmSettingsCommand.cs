// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Commands;

/// <summary>
/// Stores the model setting. The string form never prints the key.
/// </summary>
/// <param name="Preset">deepseek, openai, local or custom; null means custom</param>
/// <param name="BaseUrl">The OpenAI-compatible base URL</param>
/// <param name="ModelName">The model name</param>
/// <param name="ApiKey">null keeps the stored key, an empty string removes it, any other value replaces it</param>
public sealed record SaveLlmSettingsCommand(string? Preset, string? BaseUrl, string? ModelName, string? ApiKey)
    : IRequest<Outcome<LlmSettingsResponse>>
{
    public override string ToString() => nameof(SaveLlmSettingsCommand);
}

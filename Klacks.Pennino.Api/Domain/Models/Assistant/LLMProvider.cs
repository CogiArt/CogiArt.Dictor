// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Models.Assistant;

/// <summary>
/// The configuration a provider client is built with. Never stored as it is: the key lives encrypted in <see cref="LlmSetting"/>.
/// The string form never prints the key.
/// </summary>
public class LLMProvider
{
    public string ProviderId { get; set; } = string.Empty;

    public string ProviderName { get; set; } = string.Empty;

    public string? ApiKey { get; set; }

    public bool HasApiKey => !string.IsNullOrEmpty(ApiKey);

    public bool IsEnabled { get; set; }

    public bool RequiresApiKey { get; set; } = true;

    public string? BaseUrl { get; set; }

    public override string ToString() => $"{nameof(LLMProvider)} {ProviderId}";
}

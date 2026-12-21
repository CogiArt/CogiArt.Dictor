// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Llm.Providers;

namespace CogiArt.Dictor.Tests.Llm;

/// <summary>
/// A provider without network that answers the given letter, or fails with the error text <see cref="FailureError"/> while that is set.
/// </summary>
/// <param name="content">The answer while no failure is set</param>
internal sealed class SwitchableLlmProvider(string content) : ILLMProvider
{
    internal string? FailureError { get; set; }

    public string ProviderId => "switchable";

    public string ProviderName => "switchable";

    public bool IsEnabled => true;

    public void Configure(LLMProvider providerConfig)
    {
    }

    public Task<bool> ValidateApiKeyAsync(string apiKey) => Task.FromResult(true);

    public Task<LLMProviderResponse> ProcessAsync(LLMProviderRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(FailureError is { } error
            ? new LLMProviderResponse { Success = false, Error = error }
            : new LLMProviderResponse { Success = true, Content = content });
}

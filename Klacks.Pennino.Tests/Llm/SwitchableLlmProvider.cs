// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Assistant;
using Klacks.Pennino.Api.Domain.Services.Assistant.Providers;

namespace Klacks.Pennino.Tests.Llm;

/// <summary>
/// A provider without network that answers the given letter, or fails with <see cref="Failure"/> while that is set.
/// </summary>
/// <param name="content">The answer while no failure is set</param>
internal sealed class SwitchableLlmProvider(string content) : ILLMProvider
{
    internal LlmFailureKind? Failure { get; set; }

    public string ProviderId => "switchable";

    public string ProviderName => "switchable";

    public void Configure(LLMProvider providerConfig)
    {
    }

    public Task<LLMProviderResponse> ProcessAsync(LLMProviderRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(Failure is { } failure
            ? new LLMProviderResponse { Success = false, Failure = failure }
            : new LLMProviderResponse { Success = true, Content = content });
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Models.Assistant;
using Klacks.Pennino.Api.Domain.Services.Assistant.Providers;

namespace Klacks.Pennino.Tests.Llm;

/// <summary>
/// A provider without network: answers the given response and keeps every request it got.
/// </summary>
/// <param name="response">What every call answers</param>
internal sealed class FakeLlmProvider(LLMProviderResponse response) : ILLMProvider
{
    internal List<LLMProviderRequest> Requests { get; } = [];

    public string ProviderId => "fake";

    public string ProviderName => "fake";

    public void Configure(LLMProvider providerConfig)
    {
    }

    public Task<LLMProviderResponse> ProcessAsync(LLMProviderRequest request, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        return Task.FromResult(response);
    }

    internal static FakeLlmProvider Answering(string content, bool truncated = false) =>
        new(new LLMProviderResponse { Content = content, Success = true, OutputTruncated = truncated });
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Models.Assistant;
using Klacks.Pennino.Api.Domain.Services.Assistant.Providers;

namespace Klacks.Pennino.Tests.Llm;

/// <summary>
/// A provider without network that holds every call until the test releases it, then answers the given answer; for the bounded wait
/// of the MCP writing jobs.
/// </summary>
/// <param name="answer">The answer once released</param>
internal sealed class BlockingLlmProvider(string answer) : ILLMProvider
{
    private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public string ProviderId => "blocking";

    public string ProviderName => "blocking";

    internal int Calls { get; private set; }

    internal void Release() => _release.TrySetResult();

    public void Configure(LLMProvider providerConfig)
    {
    }

    public async Task<LLMProviderResponse> ProcessAsync(LLMProviderRequest request, CancellationToken cancellationToken = default)
    {
        Calls++;
        await _release.Task.WaitAsync(cancellationToken);
        return new LLMProviderResponse { Success = true, Content = answer };
    }
}

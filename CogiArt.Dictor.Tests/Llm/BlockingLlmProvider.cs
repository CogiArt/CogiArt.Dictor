// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Llm.Providers;

namespace CogiArt.Dictor.Tests.Llm;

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

    public bool IsEnabled => true;

    internal int Calls { get; private set; }

    internal void Release() => _release.TrySetResult();

    public void Configure(LLMProvider providerConfig)
    {
    }

    public Task<bool> ValidateApiKeyAsync(string apiKey) => Task.FromResult(true);

    public async Task<LLMProviderResponse> ProcessAsync(LLMProviderRequest request, CancellationToken cancellationToken = default)
    {
        Calls++;
        await _release.Task.WaitAsync(cancellationToken);
        return new LLMProviderResponse { Success = true, Content = answer };
    }
}

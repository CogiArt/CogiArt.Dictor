// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Llm.Providers;

namespace CogiArt.Dictor.Tests.Llm;

/// <summary>
/// A provider without network that waits until its call is cancelled and then answers a failed response instead of throwing, like the
/// catch-all of the CogiArt.Common clients does with a cancelled request.
/// </summary>
internal sealed class SwallowingLlmProvider : ILLMProvider
{
    internal const string CancelledError = "Internal error processing request: Request failed (TaskCanceledException)";

    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public string ProviderId => "swallowing";

    public string ProviderName => "swallowing";

    public bool IsEnabled => true;

    internal Task Started => _started.Task;

    public void Configure(LLMProvider providerConfig)
    {
    }

    public Task<bool> ValidateApiKeyAsync(string apiKey) => Task.FromResult(true);

    public async Task<LLMProviderResponse> ProcessAsync(LLMProviderRequest request, CancellationToken cancellationToken = default)
    {
        _started.TrySetResult();
        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return new LLMProviderResponse { Success = false, Error = CancelledError };
        }

        return new LLMProviderResponse { Success = true };
    }
}

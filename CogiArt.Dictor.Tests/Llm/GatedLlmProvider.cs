// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Llm.Providers;

namespace CogiArt.Dictor.Tests.Llm;

/// <summary>
/// A provider without network that answers the given answer at once until the test calls <see cref="Hold"/>; the next call then waits
/// until <see cref="Release"/>. With <paramref name="honourCancellation"/> false the held call ignores its cancellation, like a model
/// call that has already answered when the revocation arrives; <see cref="Cancelled"/> tells whether a held call was cancelled.
/// </summary>
/// <param name="answer">The answer of every call</param>
/// <param name="honourCancellation">True to end a held call when it is cancelled</param>
internal sealed class GatedLlmProvider(string answer, bool honourCancellation) : ILLMProvider
{
    private TaskCompletionSource? _gate;
    private TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public string ProviderId => "gated";

    public string ProviderName => "gated";

    public bool IsEnabled => true;

    internal Task Started => _started.Task;

    internal bool Cancelled { get; private set; }

    internal void Hold()
    {
        _gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    internal void Release() => _gate?.TrySetResult();

    public void Configure(LLMProvider providerConfig)
    {
    }

    public Task<bool> ValidateApiKeyAsync(string apiKey) => Task.FromResult(true);

    public async Task<LLMProviderResponse> ProcessAsync(LLMProviderRequest request, CancellationToken cancellationToken = default)
    {
        if (_gate is { } gate)
        {
            _started.TrySetResult();
            try
            {
                await (honourCancellation ? gate.Task.WaitAsync(cancellationToken) : gate.Task);
            }
            catch (OperationCanceledException)
            {
                Cancelled = true;
                throw;
            }
        }

        return new LLMProviderResponse { Success = true, Content = answer };
    }
}

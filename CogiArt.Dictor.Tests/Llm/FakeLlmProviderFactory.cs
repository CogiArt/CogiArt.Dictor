// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Llm.Providers;

namespace CogiArt.Dictor.Tests.Llm;

/// <summary>
/// Hands out a fixed provider for the default model and every task (or none, as without a usable model) and keeps the task keys it
/// was asked for.
/// </summary>
/// <param name="provider">The provider; null means "no usable model"</param>
/// <param name="modelName">The provider-side model id handed out with it</param>
internal sealed class FakeLlmProviderFactory(ILLMProvider? provider, string modelName = FakeLlmProviderFactory.ModelName) : ILlmProviderFactory
{
    internal const string ModelName = "fake-model";

    internal List<string> TaskKeys { get; } = [];

    public Task<ConfiguredLlm?> ResolveDefaultAsync(CancellationToken cancellationToken) => Resolved();

    public Task<ConfiguredLlm?> ResolveForTaskAsync(string taskKey, CancellationToken cancellationToken)
    {
        TaskKeys.Add(taskKey);
        return Resolved();
    }

    private Task<ConfiguredLlm?> Resolved() => Task.FromResult(provider is null ? null : new ConfiguredLlm(provider, modelName));
}

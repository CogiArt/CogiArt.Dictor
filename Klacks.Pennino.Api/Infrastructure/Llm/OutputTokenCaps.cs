// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Collections.Concurrent;

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// Keeps the working output-token limit per provider and model in memory (a singleton, so the limit holds for the process lifetime and
/// is learned again after a restart); a model without an entry gets <see cref="LlmPlanDefaults.MaxTokens"/>.
/// </summary>
public sealed class OutputTokenCaps : IOutputTokenCaps
{
    private readonly ConcurrentDictionary<(string ProviderId, string ModelId), int> _caps = new();

    public int For(string providerId, string modelId) =>
        _caps.TryGetValue((providerId, modelId), out var cap) ? cap : LlmPlanDefaults.MaxTokens;

    public void Remember(string providerId, string modelId, int maxTokens) => _caps[(providerId, modelId)] = maxTokens;
}

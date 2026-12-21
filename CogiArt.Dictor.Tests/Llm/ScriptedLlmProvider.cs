// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Llm.Providers;

namespace CogiArt.Dictor.Tests.Llm;

/// <summary>
/// A provider without network that answers the given answers one after the other (the last one again when they run out) and keeps
/// every request it got.
/// </summary>
/// <param name="answers">The answers in call order</param>
internal sealed class ScriptedLlmProvider(params string[] answers) : ILLMProvider
{
    private int _next;

    internal List<LLMProviderRequest> Requests { get; } = [];

    public string ProviderId => "scripted";

    public string ProviderName => "scripted";

    public bool IsEnabled => true;

    public void Configure(LLMProvider providerConfig)
    {
    }

    public Task<bool> ValidateApiKeyAsync(string apiKey) => Task.FromResult(true);

    public Task<LLMProviderResponse> ProcessAsync(LLMProviderRequest request, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        var answer = answers[Math.Min(_next++, answers.Length - 1)];
        return Task.FromResult(new LLMProviderResponse { Success = true, Content = answer });
    }
}

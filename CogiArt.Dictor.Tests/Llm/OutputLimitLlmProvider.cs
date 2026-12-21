// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Llm.Providers;

namespace CogiArt.Dictor.Tests.Llm;

/// <summary>
/// A provider without network that refuses every call asking for more than <paramref name="limit"/> output tokens with the given fixed
/// error, answers the others with the given answers one after the other (the last one again when they run out) and keeps every request.
/// </summary>
/// <param name="limit">The largest output-token limit the model accepts</param>
/// <param name="error">The fixed library error of a refused call</param>
/// <param name="answers">The answers of the accepted calls in call order</param>
internal sealed class OutputLimitLlmProvider(int limit, string error, params string[] answers) : ILLMProvider
{
    private int _next;

    internal List<LLMProviderRequest> Requests { get; } = [];

    public string ProviderId => "limited";

    public string ProviderName => "limited";

    public bool IsEnabled => true;

    public void Configure(LLMProvider providerConfig)
    {
    }

    public Task<bool> ValidateApiKeyAsync(string apiKey) => Task.FromResult(true);

    public Task<LLMProviderResponse> ProcessAsync(LLMProviderRequest request, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        if (request.MaxTokens > limit)
        {
            return Task.FromResult(new LLMProviderResponse { Success = false, Error = error });
        }

        var answer = answers[Math.Min(_next++, answers.Length - 1)];
        return Task.FromResult(new LLMProviderResponse { Success = true, Content = answer });
    }
}

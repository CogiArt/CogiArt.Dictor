// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Llm.Clients;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Infrastructure.Llm;
using Shouldly;

namespace Klacks.Pennino.Tests.Llm;

/// <summary>
/// The fixed error texts of the Klacks.Common clients map to Pennino's failure kinds; anything unknown is a provider error.
/// </summary>
[TestFixture]
public class LlmFailureKindsTests
{
    [TestCase("DeepSeek: " + LlmProviderErrorTexts.InvalidApiKey, LlmFailureKind.Unauthorized)]
    [TestCase("OpenAI: " + LlmProviderErrorTexts.AccessDenied, LlmFailureKind.Unauthorized)]
    [TestCase("OpenAI: " + LlmProviderErrorTexts.PaymentRequired, LlmFailureKind.Unauthorized)]
    [TestCase("DeepSeek: " + LlmProviderErrorTexts.InsufficientCredits, LlmFailureKind.Unauthorized)]
    [TestCase("Ollama: " + LlmProviderErrorTexts.NotFound, LlmFailureKind.NotFound)]
    [TestCase("OpenAI: " + LlmProviderErrorTexts.ModelNotAvailable, LlmFailureKind.NotFound)]
    [TestCase("DeepSeek: " + LlmProviderErrorTexts.RateLimitExceeded, LlmFailureKind.RateLimited)]
    [TestCase("Internal error processing request: Request failed (TaskCanceledException)", LlmFailureKind.Timeout)]
    [TestCase("Internal error processing request: Request failed (HttpRequestException)", LlmFailureKind.Unreachable)]
    [TestCase("DeepSeek: " + LlmProviderErrorTexts.ServerError, LlmFailureKind.ProviderError)]
    [TestCase("Invalid response from DeepSeek", LlmFailureKind.ProviderError)]
    [TestCase("", LlmFailureKind.ProviderError)]
    [TestCase(null, LlmFailureKind.ProviderError)]
    public void The_error_text_gives_the_kind(string? error, LlmFailureKind expected)
    {
        LlmFailureKinds.Of(error).ShouldBe(expected);
    }
}

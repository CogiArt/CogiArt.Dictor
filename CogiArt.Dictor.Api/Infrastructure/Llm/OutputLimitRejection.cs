// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Llm.Clients;

namespace CogiArt.Dictor.Api.Infrastructure.Llm;

/// <summary>
/// Tells whether a failed call may have been refused for its output-token limit. CogiArt.Common reports a 400 only with its own fixed
/// texts and never the provider's words: an unclassified 400 of the OpenAI-compatible and Gemini clients is
/// <see cref="LlmProviderErrorTexts.Rejected"/>; the Anthropic client answers a message naming <c>max_tokens</c> with its own
/// <see cref="AnthropicMaxTokens"/> and any other 400 with <see cref="AnthropicRejected"/>. So every unclassified 400 counts; a
/// classified error (key, credits, context length, rate limit, model) never does.
/// </summary>
public static class OutputLimitRejection
{
    public const string AnthropicMaxTokens = "max_tokens field required";
    public const string AnthropicRejected = "Anthropic rejected the request";

    private static readonly string[] Texts = [LlmProviderErrorTexts.Rejected, AnthropicMaxTokens, AnthropicRejected];

    /// <param name="error">The fixed error text of a failed response</param>
    public static bool Matches(string? error) =>
        !string.IsNullOrEmpty(error) && Texts.Any(text => error.Contains(text, StringComparison.Ordinal));
}

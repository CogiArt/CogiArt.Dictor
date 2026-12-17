// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Services;

namespace Klacks.Pennino.Api.Infrastructure.Llm.Providers.Shared;

/// <summary>
/// Logging of the reasoning_content channel for the OpenAI-compatible providers. The reasoning text is chain-of-thought and may
/// quote user data, so only its length is written (Debug level); a call whose model reasoned but wrote no content is reported at
/// Warning level with its finish_reason, because the caller then receives an empty answer.
/// </summary>
public static class ReasoningChannelLog
{
    /// <param name="logger">The provider's logger</param>
    /// <param name="providerName">Display name of the provider, for the log line</param>
    /// <param name="modelId">The model the call went to</param>
    /// <param name="reasoning">The complete reasoning_content of the call (may be empty)</param>
    /// <param name="reasoningWithoutContent">True when the call produced reasoning but no content</param>
    /// <param name="finishReason">The finish_reason reported by the API, when it sent one</param>
    public static void Write(
        ILogger logger, string providerName, string? modelId, string? reasoning, bool reasoningWithoutContent, string? finishReason)
    {
        if (!string.IsNullOrEmpty(reasoning))
        {
            logger.LogDebug("{Provider} reasoning_content ({Length} chars)", providerName, reasoning.Length);
        }

        if (reasoningWithoutContent)
        {
            logger.LogWarning(
                "{Provider} model {Model} wrote {Length} chars of reasoning but no content "
                + "(finish_reason={FinishReason}); the answer stays empty, reasoning is never shown",
                providerName, SafeText.ForLog(modelId ?? string.Empty), reasoning?.Length ?? 0, SafeText.ForLog(finishReason ?? string.Empty));
        }
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Llm.Providers.Shared;

/// <summary>
/// Decides what an OpenAI-compatible reasoning model's effective answer is, given the regular content and the reasoning_content
/// channel. The reasoning channel is chain-of-thought and is NEVER the answer; an empty answer is left to the caller.
/// </summary>
public static class ReasoningContentResolver
{
    /// <param name="content">The regular content channel (may be empty)</param>
    /// <param name="reasoning">The reasoning_content channel (may be empty)</param>
    public static ResolvedAnswer Resolve(string? content, string? reasoning) =>
        !string.IsNullOrEmpty(content)
            ? new ResolvedAnswer(content, false)
            : new ResolvedAnswer(string.Empty, !string.IsNullOrEmpty(reasoning));
}

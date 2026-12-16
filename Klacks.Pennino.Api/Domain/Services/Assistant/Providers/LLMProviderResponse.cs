// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Domain.Services.Assistant.Providers;

public class LLMProviderResponse
{
    public string Content { get; set; } = string.Empty;

    public LLMUsage Usage { get; set; } = new();

    public bool Success { get; set; } = true;

    /// <summary>
    /// Why the call failed, as a fixed kind; the provider's own error text is never kept, because it may echo request content.
    /// </summary>
    public LlmFailureKind Failure { get; set; }

    /// <summary>
    /// True when the model wrote reasoning but no content. Content is empty in that case: reasoning is never surfaced as the answer.
    /// </summary>
    public bool ReasoningWithoutContent { get; set; }

    /// <summary>
    /// True when the provider stopped because the output-token limit was reached, so the content may be cut off.
    /// </summary>
    public bool OutputTruncated { get; set; }
}

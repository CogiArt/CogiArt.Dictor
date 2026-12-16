// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Llm.Providers.Shared;

/// <summary>
/// The finish reason with which an OpenAI-compatible API reports that the output-token limit ended the answer ("length"), so the
/// content may be cut off.
/// </summary>
public static class ProviderFinishReasons
{
    public const string OpenAiLength = "length";

    public static bool IsOpenAiTruncation(string? reason) => string.Equals(reason, OpenAiLength, StringComparison.Ordinal);
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// Parameters of the planning call: output-token limit (a long letter and a deck of 20 slides with notes fit) and the lower limit of
/// the one retry when a model refuses it with a 400 (some models cap their output below <see cref="MaxTokens"/>; the working limit is
/// kept per model by <see cref="IOutputTokenCaps"/>), temperature (sober wording), Pennino's time limit of one call to the model
/// (shorter than the library client's own limit; the limit retry gets its own), and how many calls one round may make for an invalid
/// answer (the first and one retry).
/// </summary>
public static class LlmPlanDefaults
{
    public const int MaxTokens = 8000;
    public const int FallbackMaxTokens = 4096;
    public const double Temperature = 0.3;
    public const int CallTimeoutSeconds = 120;
    public const int MaxAttempts = 2;
}

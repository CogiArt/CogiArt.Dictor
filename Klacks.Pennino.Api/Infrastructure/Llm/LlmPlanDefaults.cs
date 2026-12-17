// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// Parameters of the planning call: output-token limit (a long letter fits), temperature (sober wording), the time limit of one
/// HTTP call to the model, the most bytes of its answer (2 MB; a longer answer is a provider error), and how many calls one round may make (the first and one retry after an invalid answer).
/// </summary>
public static class LlmPlanDefaults
{
    public const int MaxTokens = 4000;
    public const double Temperature = 0.3;
    public const int HttpTimeoutSeconds = 120;
    public const int MaxAttempts = 2;
    public const int MaxResponseBytes = 2 * 1024 * 1024;
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// Parameters of the planning call: output-token limit (a long letter fits), temperature (sober wording), Pennino's time limit of one
/// call to the model (shorter than the library client's own limit), and how many calls one round may make (the first and one retry
/// after an invalid answer).
/// </summary>
public static class LlmPlanDefaults
{
    public const int MaxTokens = 4000;
    public const double Temperature = 0.3;
    public const int CallTimeoutSeconds = 120;
    public const int MaxAttempts = 2;
}

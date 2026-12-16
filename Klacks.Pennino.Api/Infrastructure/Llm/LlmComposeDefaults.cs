// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// Parameters of the letter call: output-token limit (a long letter fits), temperature (sober wording) and the time limit of one
/// HTTP call to the model.
/// </summary>
public static class LlmComposeDefaults
{
    public const int MaxTokens = 4000;
    public const double Temperature = 0.4;
    public const int HttpTimeoutSeconds = 120;
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Speech.Correction;
using Klacks.Pennino.Api.Domain.Models;
using Klacks.Pennino.Api.Domain.Services.Assistant.Providers;

namespace Klacks.Pennino.Api.Infrastructure.Llm.Speech;

/// <summary>
/// One AI correction call of Klacks.Common with Pennino's configured model: one non-streaming call without tools and without any
/// thinking switch (Pennino's provider sends none). Pennino has no pseudonymisation, so the text goes to the model as it is, like an
/// order does; nothing is masked and every name of the name list may go along.
/// </summary>
/// <param name="llm">The provider client of the configured model and its model name</param>
public sealed class PenninoSpeechCorrectionModel(ConfiguredLlm llm) : ISpeechCorrectionModel
{
    public string ModelId => llm.ApiModelId;

    public bool MasksText => false;

    public string Mask(string text) => text;

    public bool MayCarry(string term) => true;

    public bool HasLeftover(string answer) => false;

    public async Task<SpeechCorrectionAnswer> CompleteAsync(SpeechCorrectionRequest request, CancellationToken cancellationToken)
    {
        var response = await llm.Provider.ProcessAsync(
            new LLMProviderRequest
            {
                ModelId = llm.ApiModelId,
                SystemPrompt = request.SystemText,
                Message = request.Message,
                Temperature = request.Temperature,
                MaxTokens = request.MaxOutputTokens,
            },
            cancellationToken);
        return new SpeechCorrectionAnswer(
            response.Success,
            response.Success ? response.Content : null,
            response.OutputTruncated,
            response.ReasoningWithoutContent,
            response.Usage.InputTokens,
            response.Usage.OutputTokens);
    }
}

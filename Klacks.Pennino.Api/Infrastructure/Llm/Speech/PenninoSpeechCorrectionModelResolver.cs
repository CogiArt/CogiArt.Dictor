// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Speech.Correction;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Exceptions;

namespace Klacks.Pennino.Api.Infrastructure.Llm.Speech;

/// <summary>
/// Finds the model for the AI correction of a transcript: Pennino's one configured model (the task "speech-correction" of the later
/// LLM area of Klacks.Common will replace this). No model, or a key that cannot be decrypted, means no correction (outcome skipped).
/// </summary>
/// <param name="providers">Builds the provider client of the configured model</param>
public sealed class PenninoSpeechCorrectionModelResolver(ILlmProviderFactory providers) : ISpeechCorrectionModelResolver
{
    public async Task<ISpeechCorrectionModel?> ResolveAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await providers.ResolveAsync(cancellationToken) is { } llm ? new PenninoSpeechCorrectionModel(llm) : null;
        }
        catch (ModelCallFailedException)
        {
            return null;
        }
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Exceptions;
using Klacks.Pennino.Api.Domain.Services.Assistant.Providers;

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// Lets the configured model write the letter in one non-streaming call: system prompt <see cref="ComposePrompt"/>, user message
/// <see cref="LlmOrderMessage"/> (the owner's texts as delimited data). Subject, salutation and closing typed in the form win over
/// the model's. An answer cut at the token limit or one that cannot be read gives the verbatim letter with a warning. No model
/// configured throws <see cref="ModelNotConfiguredException"/>, a failed or empty call <see cref="ModelCallFailedException"/>.
/// </summary>
/// <param name="providers">Builds the provider client of the configured model</param>
/// <param name="logger">Records fallbacks and failures without content</param>
public sealed class LlmComposer(ILlmProviderFactory providers, ILogger<LlmComposer> logger) : IContentComposer
{
    public ComposerKind Kind => ComposerKind.Model;

    public async Task<ComposedLetter> ComposeAsync(CompositionRequest request, CancellationToken cancellationToken)
    {
        var llm = await providers.ResolveAsync(cancellationToken) ?? throw new ModelNotConfiguredException();
        var response = await llm.Provider.ProcessAsync(
            new LLMProviderRequest
            {
                ModelId = llm.ApiModelId,
                SystemPrompt = ComposePrompt.Text,
                Message = LlmOrderMessage.Build(request),
                MaxTokens = LlmComposeDefaults.MaxTokens,
                Temperature = LlmComposeDefaults.Temperature,
            },
            cancellationToken);

        if (!response.Success)
        {
            throw new ModelCallFailedException(response.Failure);
        }

        if (response.OutputTruncated)
        {
            logger.LogWarning("The model answer was cut at the token limit; the draft is the owner's text");
            return VerbatimComposer.Compose(request, ComposeWarning.ModelTruncated);
        }

        if (string.IsNullOrWhiteSpace(response.Content))
        {
            throw new ModelCallFailedException(LlmFailureKind.EmptyAnswer);
        }

        var parsed = LlmAnswerParser.Parse(response.Content);
        if (parsed is null)
        {
            logger.LogWarning("The model answer ({Length} chars) has no readable header; the draft is the owner's text", response.Content.Length);
            return VerbatimComposer.Compose(request, ComposeWarning.ModelFormat);
        }

        var order = request.Order;
        return new ComposedLetter(
            Prefer(order.Subject, parsed.Subject),
            Prefer(order.Salutation, parsed.Salutation),
            Prefer(order.Closing, parsed.Closing),
            parsed.Body,
            ComposerKind.Model,
            ComposeWarning.None);
    }

    private static string Prefer(string formValue, string? modelValue) =>
        string.IsNullOrWhiteSpace(formValue) ? modelValue ?? string.Empty : formValue;
}

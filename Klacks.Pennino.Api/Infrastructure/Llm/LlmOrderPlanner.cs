// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Exceptions;
using Klacks.Pennino.Api.Domain.Services.Assistant.Providers;

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// Plans a round with the configured model: one non-streaming call with <see cref="PlanPrompt"/> and <see cref="PlanningMessage"/>,
/// the answer checked by <see cref="PlanAnswerParser"/>. An invalid, empty or truncated answer gets one retry that tells the model the
/// validation error; still invalid gives <see cref="LlmFailureKind.InvalidAnswer"/>. No model configured throws
/// <see cref="ModelNotConfiguredException"/>, a failed call <see cref="ModelCallFailedException"/>.
/// </summary>
/// <param name="providers">Builds the provider client of the configured model</param>
/// <param name="logger">Records refused answers without their content</param>
public sealed class LlmOrderPlanner(ILlmProviderFactory providers, ILogger<LlmOrderPlanner> logger) : IOrderPlanner
{
    private const string TruncatedError = "The answer was cut at the length limit. Write a shorter body or fewer rows.";
    private const string EmptyError = "The answer was empty.";

    public async Task<OrderPlan> PlanAsync(PlanningRequest request, CancellationToken cancellationToken)
    {
        var llm = await providers.ResolveAsync(cancellationToken) ?? throw new ModelNotConfiguredException();
        var firstMessage = PlanningMessage.Build(request);
        var message = firstMessage;
        for (var attempt = 1; attempt <= LlmPlanDefaults.MaxAttempts; attempt++)
        {
            var response = await llm.Provider.ProcessAsync(
                new LLMProviderRequest
                {
                    ModelId = llm.ApiModelId,
                    SystemPrompt = PlanPrompt.Text,
                    Message = message,
                    MaxTokens = LlmPlanDefaults.MaxTokens,
                    Temperature = LlmPlanDefaults.Temperature,
                },
                cancellationToken);
            if (!response.Success)
            {
                throw new ModelCallFailedException(response.Failure);
            }

            var answer = response.Content ?? string.Empty;
            var error = response.OutputTruncated ? TruncatedError
                : string.IsNullOrWhiteSpace(answer) ? EmptyError
                : null;
            if (error is null)
            {
                var parsed = PlanAnswerParser.Parse(answer, request.DefaultLanguage);
                if (parsed.Plan is { } plan)
                {
                    return plan;
                }

                error = parsed.Error!;
            }

            logger.LogWarning("Planning answer {Attempt} ({Length} chars) was refused: {Error}", attempt, answer.Length, SafeText.ForLog(error));
            message = PlanningMessage.Retry(firstMessage, answer, error);
        }

        throw new ModelCallFailedException(LlmFailureKind.InvalidAnswer);
    }
}

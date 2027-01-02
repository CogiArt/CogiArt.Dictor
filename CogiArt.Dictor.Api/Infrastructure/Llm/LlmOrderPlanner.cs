// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Llm.Masking;
using CogiArt.Common.Api.Llm.Providers;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Exceptions;

namespace CogiArt.Dictor.Api.Infrastructure.Llm;

/// <summary>
/// Plans a round with the model of the task <see cref="DictorLlmTasks.Writing"/> (the owner's choice in the LLM area of
/// CogiArt.Common, else the default model): one non-streaming call with <see cref="PlanPrompt"/> (plus <see cref="AboutPersonPrompt"/>,
/// built for this call only and kept nowhere) and <see cref="PlanningMessage"/>,
/// the answer checked by <see cref="PlanAnswerParser"/>. An invalid, empty or truncated answer gets one retry that tells the model the
/// validation error (the document language is checked strictly on the first answer only, so a
/// language dispute alone never fails a round); still invalid gives <see cref="LlmFailureKind.InvalidAnswer"/>, and an answer
/// with a code for a personal value that nobody gave out <see cref="LlmFailureKind.UnknownCode"/>: such an answer is never parsed, so it reaches no draft and no question.
/// A request the library did not send because the values to replace are not known gives <see cref="LlmFailureKind.OwnValuesUnknown"/>. No usable model (none chosen, switched off, no
/// key or a key that no longer opens) throws <see cref="ModelNotConfiguredException"/>, a failed call
/// <see cref="ModelCallFailedException"/> with the kind of <see cref="LlmFailureKinds"/>. Each call has Dictor's own time limit of
/// <see cref="LlmPlanDefaults.CallTimeoutSeconds"/> seconds; a cancellation by the caller is thrown, never reported as a failure. A call
/// the model refuses with an unclassified 400 (<see cref="OutputLimitRejection"/>) while it asked for more than
/// <see cref="LlmPlanDefaults.FallbackMaxTokens"/> output tokens is sent once more with that limit (its own time limit, not counted as
/// a retry of an invalid answer); when that works, <paramref name="caps"/> keeps the lower limit for the model.
/// </summary>
/// <param name="providers">Resolves the model of the writing task and its provider client</param>
/// <param name="caps">The output-token limit per provider and model, learned for the process lifetime</param>
/// <param name="logger">Records refused answers by kind and length only (the validation error can quote strings the model chose) and the
/// number of model values the server replaced in computed sheet cells, never their content; a draft whose last answer kept another
/// language than the language rule expected is recorded with the order id and the two language codes only</param>
/// <param name="ownValues">The names a model in the cloud sees as codes only, for the salutation (<see cref="SalutationName"/>)</param>
public sealed class LlmOrderPlanner(
    ILlmProviderFactory providers, IOutputTokenCaps caps, ILogger<LlmOrderPlanner> logger, ILlmMaskValueSource? ownValues = null) : IOrderPlanner
{
    private const string TruncatedError = "The answer was cut at the length limit. Write a shorter body, fewer rows or fewer or shorter slides.";
    private const string EmptyError = "The answer was empty.";
    private const string UnknownCodeError =
        "The answer held a code that stands for nothing (shown as […]). Copy a code exactly as it was given to you and never make one up.";
    private const string TruncatedKind = "truncated";
    private const string EmptyKind = "empty";
    private const string InvalidKind = "invalid";
    private const string UnknownCodeKind = "unknown code";

    public async Task<OrderPlan> PlanAsync(PlanningRequest request, CancellationToken cancellationToken)
    {
        var llm = await providers.ResolveForTaskAsync(DictorLlmTasks.Writing, cancellationToken) ?? throw new ModelNotConfiguredException();
        var firstMessage = PlanningMessage.Build(request);
        var message = firstMessage;
        var systemPrompt = PlanPrompt.Text + AboutPersonPrompt.Block(request.Person);
        var failure = LlmFailureKind.InvalidAnswer;
        for (var attempt = 1; attempt <= LlmPlanDefaults.MaxAttempts; attempt++)
        {
            var response = await CallAsync(llm, systemPrompt, message, cancellationToken);

            var answer = response.Content ?? string.Empty;
            var error = response.OutputTruncated ? TruncatedError
                : string.IsNullOrWhiteSpace(answer) ? EmptyError
                : response.UnknownPseudonyms > 0 ? UnknownCodeError
                : null;
            failure = error == UnknownCodeError ? LlmFailureKind.UnknownCode : LlmFailureKind.InvalidAnswer;
            if (error is null)
            {
                var parsed = PlanAnswerParser.Parse(answer, request.DefaultLanguage, strictLanguage: attempt < LlmPlanDefaults.MaxAttempts);
                if (parsed.Plan is { } plan)
                {
                    if (parsed.IgnoredComputedValues > 0)
                    {
                        logger.LogInformation(
                            "Planning answer {Attempt}: {Count} model values in computed sheet cells were replaced by the server's values",
                            attempt,
                            parsed.IgnoredComputedValues);
                    }

                    if (plan.Draft?.Fields.LanguageExpected is { } expected)
                    {
                        logger.LogWarning(
                            "Order {OrderId}: the draft keeps the model's language {DraftLanguage}; the language rule expected {ExpectedLanguage}",
                            request.OrderId,
                            plan.Draft.Language,
                            expected);
                    }

                    return llm.IsMasked ? await WithShortSalutationAsync(plan, request, cancellationToken) : plan;
                }

                error = parsed.Error!;
            }

            logger.LogWarning(
                "Planning answer {Attempt} ({Length} chars) was refused: {ErrorKind} ({ErrorLength} chars)",
                attempt,
                answer.Length,
                ErrorKind(error),
                error.Length);
            message = PlanningMessage.Retry(firstMessage, answer, error);
        }

        throw new ModelCallFailedException(failure);
    }

    private async Task<OrderPlan> WithShortSalutationAsync(OrderPlan plan, PlanningRequest request, CancellationToken cancellationToken)
    {
        if (plan.Draft is not { } draft || ownValues is null || await ownValues.ReadAsync(cancellationToken) is not { } values)
        {
            return plan;
        }

        var names = values.Where(value => value.Kind == LlmMaskKind.Name).Select(value => value.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var order = string.Join('\n', request.Conversation.Where(entry => entry.Author == MessageAuthor.Owner).Select(entry => entry.Text));
        return OrderPlan.Make(draft with
        {
            Fields = draft.Fields with { Salutation = SalutationName.Shorten(draft.Fields.Salutation, names, order) },
            Body = draft.TemplateKey == TemplateKeys.Markdown ? SalutationName.ShortenInMail(draft.Body, names, order) : draft.Body,
        });
    }

    private static string ErrorKind(string error) =>
        error == TruncatedError ? TruncatedKind : error == EmptyError ? EmptyKind : error == UnknownCodeError ? UnknownCodeKind : InvalidKind;

    private async Task<LLMProviderResponse> CallAsync(ConfiguredLlm llm, string systemPrompt, string message, CancellationToken cancellationToken)
    {
        var maxTokens = caps.For(llm.Provider.ProviderId, llm.ApiModelId);
        var response = await CallModelAsync(llm, systemPrompt, message, maxTokens, cancellationToken);
        if (!response.Success && maxTokens > LlmPlanDefaults.FallbackMaxTokens && OutputLimitRejection.Matches(response.Error))
        {
            logger.LogWarning(
                "The model refused the call with {MaxTokens} output tokens; one more call with {FallbackMaxTokens}",
                maxTokens,
                LlmPlanDefaults.FallbackMaxTokens);
            response = await CallModelAsync(llm, systemPrompt, message, LlmPlanDefaults.FallbackMaxTokens, cancellationToken);
            if (response.Success)
            {
                caps.Remember(llm.Provider.ProviderId, llm.ApiModelId, LlmPlanDefaults.FallbackMaxTokens);
            }
        }

        return response.Success ? response
            : throw new ModelCallFailedException(response.ValuesUnknown ? LlmFailureKind.OwnValuesUnknown : LlmFailureKinds.Of(response.Error));
    }

    private static async Task<LLMProviderResponse> CallModelAsync(
        ConfiguredLlm llm, string systemPrompt, string message, int maxTokens, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(LlmPlanDefaults.CallTimeoutSeconds));
        var response = await llm.Provider.ProcessAsync(
            new LLMProviderRequest
            {
                ModelId = llm.ApiModelId,
                SystemPrompt = systemPrompt,
                Message = message,
                MaxTokens = maxTokens,
                Temperature = LlmPlanDefaults.Temperature,
            },
            deadline.Token);
        cancellationToken.ThrowIfCancellationRequested();
        if (deadline.IsCancellationRequested && !response.Success)
        {
            throw new ModelCallFailedException(LlmFailureKind.Timeout);
        }

        return response;
    }
}

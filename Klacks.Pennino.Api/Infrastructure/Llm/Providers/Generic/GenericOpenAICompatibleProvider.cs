// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Services.Assistant.Providers;
using Klacks.Pennino.Api.Infrastructure.Llm.Providers.Base;
using Klacks.Pennino.Api.Infrastructure.Llm.Providers.Shared;

namespace Klacks.Pennino.Api.Infrastructure.Llm.Providers.Generic;

/// <summary>
/// LLM provider for any OpenAI-compatible API (DeepSeek, OpenAI, a local Ollama or LM Studio): one non-streaming chat/completions
/// call with a system prompt and one user message. A failure is answered as a response with a fixed <see cref="LlmFailureKind"/>;
/// only a cancellation by the caller is thrown.
/// </summary>
public class GenericOpenAICompatibleProvider : BaseHttpProvider
{
    private const string ChatCompletionsEndpoint = "chat/completions";
    private const string SystemRole = "system";
    private const string UserRole = "user";

    /// <param name="httpClient">The client the calls go through (base address and key are set by <see cref="BaseHttpProvider.Configure"/>)</param>
    /// <param name="logger">Records failures without their content</param>
    public GenericOpenAICompatibleProvider(HttpClient httpClient, ILogger<GenericOpenAICompatibleProvider> logger)
        : base(httpClient, logger)
    {
    }

    public override string ProviderId => _providerConfig!.ProviderId;

    public override string ProviderName => _providerConfig!.ProviderName;

    public override async Task<LLMProviderResponse> ProcessAsync(LLMProviderRequest request, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled || IsRequiredApiKeyMissing)
        {
            return CreateErrorResponse(LlmFailureKind.Unauthorized);
        }

        try
        {
            var chatRequest = new OpenAIChatRequest
            {
                Model = request.ModelId,
                Messages = BuildMessages(request),
                Temperature = request.Temperature,
                MaxTokens = request.MaxTokens,
            };

            var response = await PostJsonAsync<OpenAIChatRequest, OpenAIResponse>(
                ChatCompletionsEndpoint, chatRequest, request.ModelId, cancellationToken);
            if (response?.Choices is not { Count: > 0 })
            {
                return CreateErrorResponse(LlmFailureKind.ProviderError);
            }

            var choice = response.Choices[0];
            var answer = ReasoningContentResolver.Resolve(choice.Message?.GetContentString(), choice.Message?.ReasoningContent);
            ReasoningChannelLog.Write(
                _logger, ProviderName, request.ModelId, choice.Message?.ReasoningContent, answer.ReasoningWithoutContent, choice.FinishReason);
            return new LLMProviderResponse
            {
                Content = answer.Content,
                ReasoningWithoutContent = answer.ReasoningWithoutContent,
                OutputTruncated = ProviderFinishReasons.IsOpenAiTruncation(choice.FinishReason),
                Success = true,
                Usage = new LLMUsage
                {
                    InputTokens = response.Usage?.PromptTokens ?? 0,
                    OutputTokens = response.Usage?.CompletionTokens ?? 0,
                },
            };
        }
        catch (LLMProviderHttpException exception)
        {
            return CreateErrorResponse(FailureOf(exception.StatusCode));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("{Provider} did not answer in time", ProviderName);
            return CreateErrorResponse(LlmFailureKind.Timeout);
        }
        catch (HttpRequestException exception) when (exception.HttpRequestError == HttpRequestError.ConfigurationLimitExceeded)
        {
            _logger.LogWarning("{Provider} answered more than the response limit", ProviderName);
            return CreateErrorResponse(LlmFailureKind.ProviderError);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning("{Provider} could not be reached ({Error})", ProviderName, exception.HttpRequestError);
            return CreateErrorResponse(LlmFailureKind.Unreachable);
        }
        catch (JsonException)
        {
            _logger.LogWarning("{Provider} answered something that is not chat/completions JSON", ProviderName);
            return CreateErrorResponse(LlmFailureKind.ProviderError);
        }
    }

    private static List<OpenAIMessage> BuildMessages(LLMProviderRequest request)
    {
        var messages = new List<OpenAIMessage>();
        if (!string.IsNullOrEmpty(request.SystemPrompt))
        {
            messages.Add(new OpenAIMessage { Role = SystemRole, Content = request.SystemPrompt });
        }

        messages.Add(new OpenAIMessage { Role = UserRole, Content = request.Message });
        return messages;
    }
}

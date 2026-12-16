// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Exceptions;
using Klacks.Pennino.Api.Domain.Services.Assistant.Providers;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Makes one tiny call to the configured model (a few output tokens, at most <see cref="TimeoutSeconds"/> seconds) and answers ok or
/// the fixed kind of the failure; noModel when none is configured.
/// </summary>
/// <param name="providers">Builds the provider client of the configured model</param>
public sealed class TestLlmSettingsCommandHandler(ILlmProviderFactory providers) : IRequestHandler<TestLlmSettingsCommand, Outcome<LlmTestResponse>>
{
    public const int TimeoutSeconds = 30;

    private const int TestMaxTokens = 16;
    private const double TestTemperature = 0;
    private const string TestMessage = "Reply with the single word: ok";

    public async Task<Outcome<LlmTestResponse>> Handle(TestLlmSettingsCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var llm = await providers.ResolveAsync(cancellationToken);
            if (llm is null)
            {
                return Outcome<LlmTestResponse>.Fail(ErrorCodes.NoModel);
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
            LLMProviderResponse response;
            try
            {
                response = await llm.Provider.ProcessAsync(
                    new LLMProviderRequest { ModelId = llm.ApiModelId, Message = TestMessage, MaxTokens = TestMaxTokens, Temperature = TestTemperature },
                    timeout.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return Outcome<LlmTestResponse>.Ok(new LlmTestResponse(false, LlmFailureKind.Timeout));
            }

            return Outcome<LlmTestResponse>.Ok(response.Success
                ? new LlmTestResponse(true, null)
                : new LlmTestResponse(false, response.Failure));
        }
        catch (ModelCallFailedException exception)
        {
            return Outcome<LlmTestResponse>.Ok(new LlmTestResponse(false, exception.Kind));
        }
    }
}

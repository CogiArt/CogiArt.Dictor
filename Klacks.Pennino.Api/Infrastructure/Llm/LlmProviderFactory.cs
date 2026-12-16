// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Security.Cryptography;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Exceptions;
using Klacks.Pennino.Api.Domain.Models;
using Klacks.Pennino.Api.Domain.Models.Assistant;
using Klacks.Pennino.Api.Infrastructure.Llm.Providers.Generic;

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// Builds the provider client of the configured model from the stored setting: always the OpenAI-compatible client against the
/// stored base URL, with the decrypted key when one is stored (a local model needs none).
/// </summary>
/// <param name="httpClientFactory">Supplies the named client <see cref="HttpClientName"/></param>
/// <param name="settings">The stored setting</param>
/// <param name="protector">Decrypts the stored API key</param>
/// <param name="loggerFactory">Supplies the provider's logger</param>
/// <param name="logger">Receives the error when a stored key cannot be decrypted</param>
public sealed class LlmProviderFactory(
    IHttpClientFactory httpClientFactory,
    ILlmSettingsRepository settings,
    ISecretProtector protector,
    ILoggerFactory loggerFactory,
    ILogger<LlmProviderFactory> logger) : ILlmProviderFactory
{
    public const string HttpClientName = "pennino-llm";

    public async Task<ConfiguredLlm?> ResolveAsync(CancellationToken cancellationToken)
    {
        var setting = await settings.FindAsync(cancellationToken);
        if (setting is null)
        {
            return null;
        }

        var provider = new GenericOpenAICompatibleProvider(
            httpClientFactory.CreateClient(HttpClientName),
            loggerFactory.CreateLogger<GenericOpenAICompatibleProvider>());
        provider.Configure(new LLMProvider
        {
            ProviderId = setting.Preset,
            ProviderName = setting.Preset,
            ApiKey = UnprotectApiKey(setting),
            BaseUrl = setting.BaseUrl,
            IsEnabled = true,
            RequiresApiKey = false,
        });
        return new ConfiguredLlm(provider, setting.ModelName);
    }

    private string? UnprotectApiKey(LlmSetting setting)
    {
        if (string.IsNullOrEmpty(setting.ProtectedApiKey))
        {
            return null;
        }

        try
        {
            return protector.Unprotect(setting.ProtectedApiKey);
        }
        catch (CryptographicException exception)
        {
            logger.LogError("The stored API key cannot be decrypted ({ExceptionType}); enter the key again", exception.GetType().Name);
            throw new ModelCallFailedException(LlmFailureKind.KeyUnreadable);
        }
    }
}

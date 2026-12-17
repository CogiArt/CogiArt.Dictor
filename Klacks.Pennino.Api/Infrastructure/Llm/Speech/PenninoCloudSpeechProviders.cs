// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net.Http.Headers;
using System.Security.Cryptography;
using Klacks.Common.Api.Speech.Cloud;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Models;

namespace Klacks.Pennino.Api.Infrastructure.Llm.Speech;

/// <summary>
/// The cloud speech providers of Klacks.Common, taken from Pennino's one model setting: usable is the provider whose host the stored
/// base URL names (<see cref="CloudSpeechProviderHosts.ProviderIdFor"/> of Klacks.Common) when a key is stored. The client handed to the library is Pennino's own model client
/// (<see cref="LlmProviderFactory.HttpClientName"/>: no redirect, no proxy) with the stored base URL and the decrypted key as bearer
/// header; the key never passes through the library. No address rule is added: local, LAN and plain http addresses stay allowed, as
/// for the model itself. A key that cannot be decrypted gives no client (the library answers "no key").
/// </summary>
/// <param name="settings">The stored model setting</param>
/// <param name="protector">Decrypts the stored key</param>
/// <param name="httpClientFactory">Supplies Pennino's model client</param>
/// <param name="logger">Receives the kind of a key that cannot be decrypted, never the key</param>
public sealed class PenninoCloudSpeechProviders(
    ILlmSettingsRepository settings,
    ISecretProtector protector,
    IHttpClientFactory httpClientFactory,
    ILogger<PenninoCloudSpeechProviders> logger) : ICloudSpeechProviderSource
{
    private const string BearerScheme = "Bearer";

    public async Task<IReadOnlySet<string>> ListUsableProviderIdsAsync(CancellationToken cancellationToken)
    {
        var setting = await settings.FindAsync(cancellationToken);
        return UsableProvider(setting) is { } provider ? new HashSet<string>(StringComparer.Ordinal) { provider } : new HashSet<string>();
    }

    public async Task<HttpClient?> CreateClientAsync(string providerId, CancellationToken cancellationToken)
    {
        var setting = await settings.FindAsync(cancellationToken);
        if (setting is null
            || !string.Equals(UsableProvider(setting), providerId, StringComparison.Ordinal)
            || !LlmBaseUrl.TryNormalize(setting.BaseUrl, out var baseUrl))
        {
            return null;
        }

        string key;
        try
        {
            key = protector.Unprotect(setting.ProtectedApiKey!);
        }
        catch (CryptographicException exception)
        {
            logger.LogError("The stored API key cannot be decrypted for speech ({ExceptionType}); enter the key again", exception.GetType().Name);
            return null;
        }

        var client = httpClientFactory.CreateClient(LlmProviderFactory.HttpClientName);
        client.BaseAddress = new Uri(baseUrl);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, key);
        return client;
    }

    private static string? UsableProvider(LlmSetting? setting) =>
        setting is null || string.IsNullOrEmpty(setting.ProtectedApiKey) ? null : CloudSpeechProviderHosts.ProviderIdFor(setting.BaseUrl);
}

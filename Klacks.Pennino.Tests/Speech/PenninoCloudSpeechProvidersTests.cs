// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Security.Cryptography;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Models;
using Klacks.Pennino.Api.Infrastructure.Llm;
using Klacks.Pennino.Api.Infrastructure.Llm.Speech;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Klacks.Pennino.Tests.Speech;

/// <summary>
/// The client handed to Klacks.Common carries the stored base URL and the key as bearer header; without a key, for another provider
/// or with a key that cannot be decrypted there is none.
/// </summary>
[TestFixture]
public class PenninoCloudSpeechProvidersTests
{
    private const string Key = "sk-speech-test";

    [Test]
    public async Task An_openai_setting_with_a_key_gives_a_ready_client()
    {
        var providers = Create(Setting("https://api.openai.com/v1", Key), decrypts: true);

        var usable = await providers.ListUsableProviderIdsAsync(CancellationToken.None);
        using var client = await providers.CreateClientAsync("openai", CancellationToken.None);

        usable.ShouldBe(["openai"]);
        client.ShouldNotBeNull();
        client.BaseAddress.ShouldBe(new Uri("https://api.openai.com/v1/"));
        client.DefaultRequestHeaders.Authorization!.Scheme.ShouldBe("Bearer");
        client.DefaultRequestHeaders.Authorization.Parameter.ShouldBe(Key);
    }

    [Test]
    public async Task A_lan_or_local_model_is_no_cloud_speech_provider()
    {
        var providers = Create(Setting("http://192.168.1.20:8000/v1/", Key), decrypts: true);

        (await providers.ListUsableProviderIdsAsync(CancellationToken.None)).ShouldBeEmpty();
    }

    [Test]
    public async Task No_key_another_provider_or_an_unreadable_key_give_no_client()
    {
        var withoutKey = Create(Setting("https://api.openai.com/v1/", null), decrypts: true);
        var withKey = Create(Setting("https://api.openai.com/v1/", Key), decrypts: true);
        var unreadable = Create(Setting("https://api.openai.com/v1/", Key), decrypts: false);

        (await withoutKey.ListUsableProviderIdsAsync(CancellationToken.None)).ShouldBeEmpty();
        (await withoutKey.CreateClientAsync("openai", CancellationToken.None)).ShouldBeNull();
        (await withKey.CreateClientAsync("groq", CancellationToken.None)).ShouldBeNull();
        (await unreadable.CreateClientAsync("openai", CancellationToken.None)).ShouldBeNull();
    }

    private static LlmSetting Setting(string baseUrl, string? key) =>
        new() { Id = 1, Preset = "custom", BaseUrl = baseUrl, ModelName = "model", ProtectedApiKey = key is null ? null : "protected:" + key };

    private static PenninoCloudSpeechProviders Create(LlmSetting setting, bool decrypts)
    {
        var services = new ServiceCollection();
        services.AddHttpClient(LlmProviderFactory.HttpClientName);
        var factory = services.BuildServiceProvider().GetRequiredService<IHttpClientFactory>();
        return new PenninoCloudSpeechProviders(
            new FixedSettings(setting), new PrefixProtector(decrypts), factory, NullLogger<PenninoCloudSpeechProviders>.Instance);
    }

    private sealed class FixedSettings(LlmSetting setting) : ILlmSettingsRepository
    {
        public Task<LlmSetting?> FindAsync(CancellationToken cancellationToken) => Task.FromResult<LlmSetting?>(setting);

        public Task SaveAsync(LlmSetting value, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task DeleteAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class PrefixProtector(bool decrypts) : ISecretProtector
    {
        private const string Prefix = "protected:";

        public string Protect(string plainText) => Prefix + plainText;

        public string Unprotect(string protectedText) =>
            decrypts ? protectedText[Prefix.Length..] : throw new CryptographicException();
    }
}

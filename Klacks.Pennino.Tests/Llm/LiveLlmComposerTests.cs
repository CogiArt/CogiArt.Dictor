// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models;
using Klacks.Pennino.Api.Domain.Models.Assistant;
using Klacks.Pennino.Api.Domain.Models.Orders;
using Klacks.Pennino.Api.Infrastructure.Llm;
using Klacks.Pennino.Api.Infrastructure.Llm.Providers.Generic;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Klacks.Pennino.Tests.Llm;

/// <summary>
/// Opt-in: one real call to DeepSeek with the key from <c>PENNINO_TEST_LLM_KEY</c>. Never runs by default (explicit); the key is
/// neither set nor printed here.
/// </summary>
[TestFixture]
[Explicit("Calls a real model over the network; run on purpose with PENNINO_TEST_LLM_KEY set.")]
[Category("LiveLlm")]
public class LiveLlmComposerTests
{
    private const string KeyVariable = "PENNINO_TEST_LLM_KEY";

    [Test]
    public async Task DeepSeek_writes_a_readable_letter()
    {
        var key = Environment.GetEnvironmentVariable(KeyVariable);
        if (string.IsNullOrWhiteSpace(key))
        {
            Assert.Ignore($"{KeyVariable} is not set.");
        }

        var preset = LlmPresets.All.Single(candidate => candidate.Key == LlmPresets.DeepSeek);
        var provider = new GenericOpenAICompatibleProvider(
            new HttpClient { Timeout = TimeSpan.FromSeconds(LlmComposeDefaults.HttpTimeoutSeconds) },
            NullLogger<GenericOpenAICompatibleProvider>.Instance);
        provider.Configure(new LLMProvider
        {
            ProviderId = preset.Key, ProviderName = preset.Key, ApiKey = key, BaseUrl = preset.BaseUrl, IsEnabled = true,
        });
        var composer = new LlmComposer(new FixedFactory(new ConfiguredLlm(provider, preset.ModelName)), NullLogger<LlmComposer>.Instance);
        var order = new Order { Recipient = "Vermietung AG\nSeestrasse 5\n8002 Zürich", UseModel = true };

        var letter = await composer.ComposeAsync(
            new CompositionRequest(order, ["Kündige meine Wohnung an der Seestrasse 5 auf den 31. März 2027, mit Dank für die gute Zeit."], null),
            CancellationToken.None);

        TestContext.Out.WriteLine($"Subject: {letter.Subject}");
        TestContext.Out.WriteLine(letter.Body);
        letter.ComposedBy.ShouldBe(ComposerKind.Model);
        letter.Warning.ShouldBe(ComposeWarning.None);
        letter.Body.ShouldNotContain("ß");
    }

    private sealed class FixedFactory(ConfiguredLlm llm) : Klacks.Pennino.Api.Application.Interfaces.ILlmProviderFactory
    {
        public Task<ConfiguredLlm?> ResolveAsync(CancellationToken cancellationToken) => Task.FromResult<ConfiguredLlm?>(llm);
    }
}

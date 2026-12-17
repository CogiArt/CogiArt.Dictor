// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Llm.Speech;
using Shouldly;

namespace Klacks.Pennino.Tests.Speech;

/// <summary>
/// The cloud speech provider of Pennino's model setting is found by the host of its base URL only.
/// </summary>
[TestFixture]
public class CloudSpeechHostsTests
{
    [TestCase("https://api.openai.com/v1/", "openai")]
    [TestCase("https://API.OpenAI.com/v1", "openai")]
    [TestCase("https://api.mistral.ai/v1/", "mistral")]
    [TestCase("https://api.groq.com/openai/v1/", "groq")]
    public void A_known_host_is_its_provider(string baseUrl, string provider)
    {
        CloudSpeechHosts.ProviderOf(baseUrl).ShouldBe(provider);
    }

    [TestCase("https://api.deepseek.com/")]
    [TestCase("http://127.0.0.1:11434/v1/")]
    [TestCase("http://192.168.1.20:8000/v1/")]
    [TestCase("https://api.openai.com.evil.example/v1/")]
    [TestCase("not a url")]
    [TestCase(null)]
    public void Any_other_address_is_no_cloud_speech_provider(string? baseUrl)
    {
        CloudSpeechHosts.ProviderOf(baseUrl).ShouldBeNull();
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Speech.Cloud;

namespace Klacks.Pennino.Api.Infrastructure.Llm.Speech;

/// <summary>
/// Which cloud speech provider of Klacks.Common the one model setting of Pennino is: found by the host of its base URL (OpenAI,
/// Mistral, Groq). Any other host (DeepSeek, a local or LAN model, a custom endpoint) is no cloud speech provider.
/// </summary>
public static class CloudSpeechHosts
{
    public const string OpenAiHost = "api.openai.com";
    public const string MistralHost = "api.mistral.ai";
    public const string GroqHost = "api.groq.com";

    private static readonly IReadOnlyDictionary<string, string> ProviderByHost = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [OpenAiHost] = CloudSpeechModels.OpenAiProviderId,
        [MistralHost] = CloudSpeechModels.MistralProviderId,
        [GroqHost] = CloudSpeechModels.GroqProviderId,
    };

    /// <param name="baseUrl">The stored base URL of the model setting</param>
    /// <returns>The provider id of Klacks.Common; null when the host is none of the three</returns>
    public static string? ProviderOf(string? baseUrl) =>
        Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) && ProviderByHost.TryGetValue(uri.Host, out var provider) ? provider : null;
}

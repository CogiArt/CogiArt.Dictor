// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Speech;

namespace Klacks.Pennino.Api.Infrastructure.Llm.Speech;

/// <summary>
/// Pennino's configuration of the local speech service (section <c>Speech</c>): <c>LocalSttUrl</c> (Klacks.Stt), <c>ApiKey</c> (its
/// bearer key, never logged), <c>CleanupUrl</c> and <c>CleanupModel</c> (optional local cleanup), bound into the options of
/// Klacks.Common. Without an address (key missing or empty) Pennino runs without a local speech service: only the cloud models of the
/// model setting are offered, the local address is never asked and there is no voice
/// (<see cref="KcSpeechOptions.LocalSttAvailable"/> off; the unused address keeps the library default, so the start does not fail on
/// an empty value). With an address the local service counts as there. No rule about the host: local, LAN and plain http addresses
/// are allowed (owner rule).
/// </summary>
public static class PenninoSpeechSettings
{
    public const string SectionName = "Speech";
    public const string LocalSttUrlKey = SectionName + ":" + nameof(KcSpeechOptions.LocalSttUrl);

    /// <param name="configuration">The app configuration</param>
    /// <param name="options">The speech options of Klacks.Common</param>
    public static void Bind(IConfiguration configuration, KcSpeechOptions options)
    {
        configuration.GetSection(SectionName).Bind(options);
        options.LocalSttAvailable = !string.IsNullOrWhiteSpace(configuration[LocalSttUrlKey]);
        if (!options.LocalSttAvailable)
        {
            options.LocalSttUrl = KcSpeechOptions.DefaultLocalSttUrl;
        }
    }
}

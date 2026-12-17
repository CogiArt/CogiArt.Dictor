// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Speech;

namespace Klacks.Pennino.Api.Infrastructure.Llm.Speech;

/// <summary>
/// Pennino's configuration of the local speech service (section <c>Speech</c>): <c>LocalSttUrl</c> (Klacks.Stt), <c>ApiKey</c> (its
/// bearer key, never logged), <c>CleanupUrl</c> and <c>CleanupModel</c> (optional local cleanup), bound into the options of
/// Klacks.Common. A missing value keeps the library default; without an address that is
/// <see cref="KcSpeechOptions.DefaultLocalSttUrl"/> on this computer, where a Klacks.Stt may run. No rule about the host: local, LAN and plain http
/// addresses are allowed (owner rule).
/// </summary>
public static class PenninoSpeechSettings
{
    public const string SectionName = "Speech";

    /// <param name="configuration">The app configuration</param>
    /// <param name="options">The speech options of Klacks.Common</param>
    public static void Bind(IConfiguration configuration, KcSpeechOptions options) =>
        configuration.GetSection(SectionName).Bind(options);
}

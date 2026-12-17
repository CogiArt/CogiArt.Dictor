// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Speech.Status;
using Klacks.Common.Api.Speech.Stt;
using Klacks.Common.Api.Speech.Transcription;

namespace Klacks.Pennino.Tests.Speech;

/// <summary>
/// Stands in for Klacks.Stt without network: healthy, lists the default recognition model and answers every recording with the
/// given text (or the given failure). Counts the recordings it got.
/// </summary>
/// <param name="text">The recognised text</param>
/// <param name="failure">A failure instead of a text; null for none</param>
internal sealed class StubLocalSttClient(string text, SpeechFailureKind? failure = null) : ILocalSttClient, ILocalSpeechModelsClient
{
    internal int Recordings { get; private set; }

    public Task<SpeechFailureKind?> CheckHealthAsync(string serviceUrl, CancellationToken cancellationToken) =>
        Task.FromResult<SpeechFailureKind?>(null);

    public Task<SpeechTranscriptionResult> TranscribeAsync(
        string serviceUrl, byte[] wav, string language, string model, CancellationToken cancellationToken)
    {
        Recordings++;
        return Task.FromResult(failure is { } kind ? SpeechTranscriptionResult.Failed(kind) : SpeechTranscriptionResult.Transcribed(text, null, null));
    }

    public Task<IReadOnlySet<string>?> ListInstalledAsync(string serviceUrl, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<string>?>(new HashSet<string> { Klacks.Common.Api.Speech.Settings.SpeechModelIds.Recognition });
}

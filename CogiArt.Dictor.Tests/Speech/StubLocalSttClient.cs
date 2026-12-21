// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Speech.Install;
using CogiArt.Common.Api.Speech.Status;
using CogiArt.Common.Api.Speech.Stt;
using CogiArt.Common.Api.Speech.Transcription;

namespace CogiArt.Dictor.Tests.Speech;

/// <summary>
/// Stands in for Klacks.Stt without network: healthy, lists the default recognition model and answers every recording with the
/// given text (or the given failure); installs every model at once. Counts the recordings it got and keeps the installed model ids.
/// </summary>
/// <param name="text">The recognised text</param>
/// <param name="failure">A failure instead of a text; null for none</param>
internal sealed class StubLocalSttClient(string text, SpeechFailureKind? failure = null) : ILocalSttClient, ILocalSpeechModelsClient
{
    internal int Recordings { get; private set; }

    internal List<string> Installs { get; } = [];

    public Task<SpeechFailureKind?> CheckHealthAsync(string serviceUrl, CancellationToken cancellationToken) =>
        Task.FromResult<SpeechFailureKind?>(null);

    public Task<SpeechTranscriptionResult> TranscribeAsync(
        string serviceUrl, byte[] wav, string language, string model, CancellationToken cancellationToken)
    {
        Recordings++;
        return Task.FromResult(failure is { } kind ? SpeechTranscriptionResult.Failed(kind) : SpeechTranscriptionResult.Transcribed(text, null, null));
    }

    public Task<IReadOnlySet<string>?> ListInstalledAsync(string serviceUrl, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<string>?>(new HashSet<string> { CogiArt.Common.Api.Speech.Settings.SpeechModelIds.Recognition });

    public Task<SpeechModelInstallOutcome> InstallAsync(string serviceUrl, string modelId, CancellationToken cancellationToken)
    {
        Installs.Add(modelId);
        return Task.FromResult(SpeechModelInstallOutcome.Installed);
    }
}

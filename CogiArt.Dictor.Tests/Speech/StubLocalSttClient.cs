// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Speech.Install;
using CogiArt.Common.Api.Speech.Status;
using CogiArt.Common.Api.Speech.Stt;
using CogiArt.Common.Api.Speech.Transcription;

namespace CogiArt.Dictor.Tests.Speech;

/// <summary>
/// Stands in for Klacks.Stt without network: healthy, lists <see cref="Models"/> (the default recognition model unless a test
/// changes it; null answers no list) and answers every recording with the given text (or the given failure); installs every model
/// at once. Counts the recordings it got and keeps the ids asked to be installed.
/// </summary>
/// <param name="text">The recognised text</param>
/// <param name="failure">A failure instead of a text; null for none</param>
internal sealed class StubLocalSttClient(string text, SpeechFailureKind? failure = null) : ILocalSttClient, ILocalSpeechModelsClient
{
    internal int Recordings { get; private set; }

    internal List<string> Installs { get; } = [];

    internal HashSet<string>? Models { get; set; } = [CogiArt.Common.Api.Speech.Settings.SpeechModelIds.Recognition];

    public Task<SpeechFailureKind?> CheckHealthAsync(string serviceUrl, CancellationToken cancellationToken) =>
        Task.FromResult<SpeechFailureKind?>(null);

    public Task<SpeechTranscriptionResult> TranscribeAsync(
        string serviceUrl, byte[] wav, string language, string model, CancellationToken cancellationToken)
    {
        Recordings++;
        return Task.FromResult(failure is { } kind ? SpeechTranscriptionResult.Failed(kind) : SpeechTranscriptionResult.Transcribed(text, null, null));
    }

    public Task<IReadOnlySet<string>?> ListInstalledAsync(string serviceUrl, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<string>?>(Models is null ? null : new HashSet<string>(Models));

    public Task<SpeechModelInstallOutcome> InstallAsync(string serviceUrl, string modelId, CancellationToken cancellationToken)
    {
        Installs.Add(modelId);
        Models?.Add(modelId);
        return Task.FromResult(SpeechModelInstallOutcome.Installed);
    }
}

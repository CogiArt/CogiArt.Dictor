// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Shouldly;

namespace CogiArt.Dictor.Tests.Scripts;

/// <summary>
/// The speech models (scripts/dictor-stt.ps1) are downloaded only with consent: asked with size and source, or given by the switch
/// when nobody can be asked; after the yes exactly the named models are installed. Without consent nothing is asked of the service,
/// and the server installs none by itself. The speech service is a fake one on loopback; nothing is downloaded.
/// </summary>
[TestFixture]
[Platform("Win")]
public class SpeechModelConsentTests
{
    private const string Source = "https://github.com/HeribertG/Klacks.Stt/releases/tag/speech-model-parakeet-tdt-0.6b-v3-int8-r1";
    private const string VoiceSource = "github.com/k2-fsa/sherpa-onnx";
    private const string Recognition = "parakeet-tdt-0.6b-v3-int8";
    private const string Voice = "supertonic-3-int8";

    private ScriptSandbox _sandbox = null!;

    [SetUp]
    public void SetUp() => _sandbox = new ScriptSandbox();

    [TearDown]
    public void TearDown() => _sandbox.Dispose();

    [Test]
    public void Without_a_way_to_ask_nothing_is_downloaded()
    {
        using var service = new FakeSpeechService();

        var run = Resolve(service, string.Empty, string.Empty);

        service.Installs.ShouldBeEmpty();
        run.Output.ShouldContain("488 MB");
        run.Output.ShouldContain("129 MB");
        run.Output.ShouldContain("together about 616 MB");
        run.Output.ShouldContain(Source);
        run.Output.ShouldContain(VoiceSource);
        run.Output.ShouldContain("-DownloadSpeechModel");
    }

    [Test]
    public void With_only_the_voice_missing_only_the_voice_is_named_and_installed()
    {
        using var service = new FakeSpeechService(Recognition);

        var run = Resolve(service, Answering("y"), string.Empty);

        run.Output.ShouldContain("129 MB");
        run.Output.ShouldNotContain("488 MB");
        run.Output.ShouldNotContain("together");
        service.Installs.ShouldBe([Voice]);
    }

    [Test]
    public void With_every_model_there_nothing_is_asked_or_installed()
    {
        using var service = new FakeSpeechService(Recognition, Voice);

        var run = Resolve(service, Answering("y"), "-Download");

        run.Output.ShouldNotContain("MB");
        service.Installs.ShouldBeEmpty();
    }

    [Test]
    public void The_switch_installs_the_missing_models_without_a_question()
    {
        using var service = new FakeSpeechService();

        var run = Resolve(service, string.Empty, "-Download");

        run.Output.ShouldNotContain("ASKED");
        service.Installs.ShouldBe([Recognition, Voice]);
    }

    [TestCase("y", true)]
    [TestCase("j", true)]
    [TestCase("n", false)]
    [TestCase("", false)]
    public void The_question_names_size_and_source_and_only_yes_installs_the_named_models(string answer, bool downloads)
    {
        using var service = new FakeSpeechService();

        var run = Resolve(service, Answering(answer), string.Empty);

        run.Output.Split("ASKED").Length.ShouldBe(2);
        run.Output.ShouldContain("488 MB");
        run.Output.ShouldContain("129 MB");
        run.Output.ShouldContain("together about 616 MB");
        run.Output.ShouldContain(Source);
        service.Installs.ShouldBe(downloads ? [Recognition, Voice] : []);
    }

    [TestCase("-Download")]
    [TestCase("")]
    public void A_service_that_does_not_list_its_models_gets_no_installation_and_no_question(string switches)
    {
        using var service = new FakeSpeechService { Listing = false };

        var run = Resolve(service, Answering("y"), switches);

        run.Output.ShouldNotContain("ASKED");
        run.Output.ShouldContain("nothing is downloaded");
        service.Installs.ShouldBeEmpty();
    }

    [Test]
    public void The_started_server_keeps_the_speech_address_and_gets_no_permission_to_install_by_itself()
    {
        _sandbox.WithSubmodule();
        _sandbox.WithBuiltUi();
        _sandbox.Environment["Speech__LocalSttUrl"] = "http://127.0.0.1:1/";
        _sandbox.Environment["FAKE_STT"] = "1";
        _sandbox.Tool("dotnet", """
            @echo off
            echo [%Speech__LocalSttUrl%][%Speech__InstallVoiceModel%][%Speech__AutoInstallModels%]>"%~dp0..\server-speech.txt"
            exit /b 1
            """);

        _sandbox.Start();

        File.ReadAllText(_sandbox.Path("server-speech.txt")).Trim().ShouldBe("[http://127.0.0.1:1/][][]");
    }

    private static string Answering(string answer) =>
        "function Test-DictorSttCanAsk { $true }; function global:Read-Host { param($Prompt) Write-Host \"ASKED $Prompt\"; '" + answer + "' }; ";

    private ScriptRun Resolve(FakeSpeechService service, string answering, string switches) => _sandbox.Command(
        $". '{_sandbox.Path("scripts", "dictor-stt.ps1")}'; " +
        answering +
        $"Resolve-DictorSttModels -BaseUrl '{service.Url}' -ModelDirectory '' -TimeoutMinutes 1 {switches}");
}

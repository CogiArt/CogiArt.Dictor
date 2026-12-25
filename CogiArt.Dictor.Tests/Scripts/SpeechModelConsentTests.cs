// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Shouldly;

namespace CogiArt.Dictor.Tests.Scripts;

/// <summary>
/// The speech models (scripts/dictor-stt.ps1) are downloaded only with consent: asked with size and source, or given by the switch
/// when nobody can be asked. Without consent the server is started so that it cannot download them either. The requests to
/// Klacks.Stt and the download job are replaced; nothing is downloaded.
/// </summary>
[TestFixture]
[Platform("Win")]
public class SpeechModelConsentTests
{
    private const string Started = "DOWNLOAD-STARTED";
    private const string Source = "github.com/k2-fsa/sherpa-onnx";
    private const string Recognition = "parakeet-tdt-0.6b-v3-int8";
    private const string Voice = "supertonic-3-int8";
    private const string NoLocalSpeech = "SETTING Speech__LocalSttUrl= ;";
    private const string NoVoice = "SETTING Speech__InstallVoiceModel=false;";

    private ScriptSandbox _sandbox = null!;

    [SetUp]
    public void SetUp() => _sandbox = new ScriptSandbox();

    [TearDown]
    public void TearDown() => _sandbox.Dispose();

    [Test]
    public void Without_a_way_to_ask_nothing_is_downloaded_and_the_server_gets_no_local_speech()
    {
        var run = Resolve([], string.Empty, "-Own");

        run.Output.ShouldNotContain(Started);
        run.Output.ShouldContain("466 MB");
        run.Output.ShouldContain("123 MB");
        run.Output.ShouldContain(Source);
        run.Output.ShouldContain("-DownloadSpeechModel");
        run.Output.ShouldContain(NoLocalSpeech);
    }

    [Test]
    public void With_only_the_voice_missing_only_the_voice_is_named_and_kept_from_the_server()
    {
        var run = Resolve([Recognition], string.Empty, "-Own");

        run.Output.ShouldContain("123 MB");
        run.Output.ShouldNotContain("466 MB");
        run.Output.ShouldContain(NoVoice);
        run.Output.ShouldNotContain(NoLocalSpeech);
    }

    [Test]
    public void With_every_model_there_nothing_is_asked_or_changed()
    {
        var run = Resolve([Recognition, Voice], string.Empty, "-Own");

        run.Output.ShouldNotContain("MB");
        run.Output.ShouldNotContain("SETTING");
    }

    [Test]
    public void The_switch_downloads_without_a_question()
    {
        var run = Resolve([], string.Empty, "-Own -Download");

        run.Output.ShouldContain(Started);
        run.Output.ShouldNotContain("SETTING");
    }

    [TestCase("y", true)]
    [TestCase("j", true)]
    [TestCase("n", false)]
    [TestCase("", false)]
    public void The_question_names_size_and_source_and_only_yes_downloads(string answer, bool downloads)
    {
        var run = Resolve([], Answering(answer), "-Own");

        run.Output.ShouldContain("ASKED");
        run.Output.ShouldContain("466 MB");
        run.Output.ShouldContain(Source);
        run.Output.Contains(Started).ShouldBe(downloads);
        run.Output.Contains(NoLocalSpeech).ShouldBe(!downloads);
    }

    [Test]
    public void A_service_of_another_app_is_not_loaded_by_the_script()
    {
        var run = Resolve([], Answering("y"), string.Empty);

        run.Output.ShouldContain("ASKED");
        run.Output.ShouldNotContain(Started);
        run.Output.ShouldNotContain("SETTING");
    }

    [Test]
    public void The_started_server_is_handed_the_setting_that_keeps_it_from_downloading()
    {
        _sandbox.WithSubmodule();
        _sandbox.WithBuiltUi();
        _sandbox.Environment["Speech__LocalSttUrl"] = "http://127.0.0.1:1/";
        _sandbox.Environment["FAKE_STT"] = "1";
        _sandbox.Tool("dotnet", """
            @echo off
            echo [%Speech__LocalSttUrl%]>"%~dp0..\server-speech.txt"
            exit /b 1
            """);

        _sandbox.Start();

        File.ReadAllText(_sandbox.Path("server-speech.txt")).Trim().ShouldBe("[ ]");
    }

    private static string Answering(string answer) =>
        "function Test-DictorSttCanAsk { $true }; function global:Read-Host { param($Prompt) Write-Host \"ASKED $Prompt\"; '" + answer + "' }; ";

    private ScriptRun Resolve(string[] installed, string answering, string switches) => _sandbox.Command(
        $". '{_sandbox.Path("scripts", "dictor-stt.ps1")}'; " +
        $"function global:Invoke-RestMethod {{ [pscustomobject]@{{ data = @({string.Join(',', installed.Select(id => $"[pscustomobject]@{{ id = '{id}' }}"))}) }} }}; " +
        $"function global:Start-ThreadJob {{ Write-Host '{Started}'; throw 'stop' }}; " +
        answering +
        $"try {{ Resolve-DictorSttModels -BaseUrl 'http://127.0.0.1:1/' -ModelDirectory '' -TimeoutMinutes 1 {switches} }} catch {{ }}; " +
        "foreach ($entry in $DictorSttServerSettings.GetEnumerator()) { Write-Host \"SETTING $($entry.Key)=$($entry.Value);\" }");
}

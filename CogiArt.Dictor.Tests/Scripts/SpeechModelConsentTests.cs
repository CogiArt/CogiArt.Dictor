// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Shouldly;

namespace CogiArt.Dictor.Tests.Scripts;

/// <summary>
/// The speech model (scripts/dictor-stt.ps1) is downloaded only with consent: asked with size and source, or given by the switch
/// when nobody can be asked. The request to Klacks.Stt and the download job are replaced; nothing is downloaded.
/// </summary>
[TestFixture]
[Platform("Win")]
public class SpeechModelConsentTests
{
    private const string Started = "DOWNLOAD-STARTED";
    private const string Source = "github.com/k2-fsa/sherpa-onnx";

    private ScriptSandbox _sandbox = null!;

    [SetUp]
    public void SetUp() => _sandbox = new ScriptSandbox();

    [TearDown]
    public void TearDown() => _sandbox.Dispose();

    [Test]
    public void Without_a_way_to_ask_nothing_is_downloaded_and_the_switch_is_named()
    {
        var run = Install(string.Empty, string.Empty);

        run.Output.ShouldNotContain(Started);
        run.Output.ShouldContain("466 MB");
        run.Output.ShouldContain(Source);
        run.Output.ShouldContain("-DownloadSpeechModel");
    }

    [Test]
    public void The_switch_downloads_without_a_question()
    {
        var run = Install(string.Empty, "-Download");

        run.Output.ShouldContain(Started);
    }

    [TestCase("y", true)]
    [TestCase("j", true)]
    [TestCase("n", false)]
    [TestCase("", false)]
    public void The_question_names_size_and_source_and_only_yes_downloads(string answer, bool downloads)
    {
        var run = Install(
            "function Test-DictorSttCanAsk { $true }; function global:Read-Host { param($Prompt) Write-Host \"ASKED $Prompt\"; '" + answer + "' }; ",
            string.Empty);

        run.Output.ShouldContain("ASKED");
        run.Output.ShouldContain("466 MB");
        run.Output.ShouldContain(Source);
        run.Output.Contains(Started).ShouldBe(downloads);
    }

    private ScriptRun Install(string answering, string switches) => _sandbox.Command(
        $". '{_sandbox.Path("scripts", "dictor-stt.ps1")}'; " +
        "function global:Invoke-RestMethod { [pscustomobject]@{ data = @([pscustomobject]@{ id = 'another' }) } }; " +
        $"function global:Start-ThreadJob {{ Write-Host '{Started}'; throw 'stop' }}; " +
        answering +
        $"try {{ Install-DictorSttModel -BaseUrl 'http://127.0.0.1:1/' -ModelDirectory '' -TimeoutMinutes 1 {switches} }} catch {{ }}");
}

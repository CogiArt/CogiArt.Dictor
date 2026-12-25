// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Shouldly;

namespace CogiArt.Dictor.Tests.Scripts;

/// <summary>
/// The first start of the desktop shell (scripts/start-shell.ps1): a missing Rust ends in one sentence before anything is built,
/// and the shell is built with the Node.js on PATH when it fits, else with the installed one. cargo, npm and npx are fakes.
/// </summary>
[TestFixture]
[Platform("Win")]
public class ShellStartScriptTests
{
    private const string PathLog = "npx.log";
    private const string InstalledLog = "installed.log";

    private ScriptSandbox _sandbox = null!;

    [SetUp]
    public void SetUp()
    {
        _sandbox = new ScriptSandbox();
        _sandbox.Write(_sandbox.Path("CogiArt.Dictor.Shell", "package.json"), "{}");
        _sandbox.Tool("npx", $"@echo %*>>\"%~dp0..\\{PathLog}\"");
    }

    [TearDown]
    public void TearDown() => _sandbox.Dispose();

    [Test]
    public void Without_Rust_one_sentence_says_so_and_nothing_is_built()
    {
        var run = StartShell();

        run.ExitCode.ShouldNotBe(0);
        run.Output.ShouldContain("rustup.rs");
        _sandbox.NpmLog().ShouldBeEmpty();
        Log(PathLog).ShouldBeEmpty();
    }

    [Test]
    public void A_fitting_Node_on_PATH_is_used()
    {
        Cargo();
        InstalledNode("20.10.0");

        StartShell();

        Log(PathLog).ShouldContain("tauri build");
        Log(InstalledLog).ShouldBeEmpty();
    }

    [Test]
    public void The_installed_Node_is_used_when_the_one_on_PATH_does_not_fit()
    {
        Cargo();
        _sandbox.Node("20.10.0");
        InstalledNode("24.15.0");

        StartShell();

        Log(InstalledLog).ShouldContain("tauri build");
        Log(PathLog).ShouldBeEmpty();
    }

    [Test]
    public void No_fitting_Node_stops_before_npm()
    {
        Cargo();
        _sandbox.Node("20.10.0");

        var run = StartShell();

        run.ExitCode.ShouldNotBe(0);
        run.Output.ShouldContain("22.22.3");
        _sandbox.NpmLog().ShouldBeEmpty();
    }

    private void Cargo() => _sandbox.Tool("cargo", "@exit /b 0");

    private void InstalledNode(string version)
    {
        var folder = _sandbox.Folder("programfiles", "nodejs");
        _sandbox.Write(Path.Combine(folder, "node.cmd"), $"@echo v{version}");
        _sandbox.Write(Path.Combine(folder, "npm.cmd"), "@mkdir node_modules 2>nul");
        _sandbox.Write(Path.Combine(folder, "npx.cmd"), $"@echo %*>>\"%~dp0..\\..\\{InstalledLog}\"");
    }

    private ScriptRun StartShell() => _sandbox.Command(
        $"$env:ProgramFiles = '{_sandbox.Folder("programfiles")}'; function global:Get-Process {{ }}; " +
        $"& '{_sandbox.Path("scripts", "start-shell.ps1")}'; exit $LASTEXITCODE");

    private string Log(string name) => File.Exists(_sandbox.Path(name)) ? File.ReadAllText(_sandbox.Path(name)) : string.Empty;
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Shouldly;

namespace CogiArt.Dictor.Tests.Architecture;

/// <summary>
/// Only the preview converter may start a process (LibreOffice headless); no other API file names the process API.
/// </summary>
[TestFixture]
public class ProcessStartGuardTests
{
    internal const string PreviewConverterFile = "Infrastructure/Preview/LibreOfficePreviewConverter.cs";

    private static readonly string[] ForbiddenTokens = ["Process.Start", "ProcessStartInfo", "new Process(", "System.Diagnostics.Process"];

    [Test]
    public void No_api_file_but_the_preview_converter_starts_a_process()
    {
        SourceTokenScan.ScanApi(ForbiddenTokens, [PreviewConverterFile]).ShouldBeEmpty();
    }

    [TestCase("Process.Start(\"cmd.exe\");", "Infrastructure/Other.cs", "Process.Start")]
    [TestCase("var info = new ProcessStartInfo(path);", "Application/Services/X.cs", "ProcessStartInfo")]
    public void The_guard_detects_a_process_start_elsewhere(string source, string path, string expected)
    {
        SourceTokenScan.Find(source, path, ForbiddenTokens, [PreviewConverterFile]).ShouldContain(expected);
    }

    [Test]
    public void The_preview_converter_may_start_its_process()
    {
        SourceTokenScan.Find("Process.Start(info);", PreviewConverterFile, ForbiddenTokens, [PreviewConverterFile]).ShouldBeEmpty();
    }
}

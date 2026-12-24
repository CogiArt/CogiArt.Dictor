// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Infrastructure.Preview;
using Shouldly;

namespace CogiArt.Dictor.Tests.Preview;

/// <summary>
/// LibreOffice reads documents made from foreign text: it gets none of Dictor's settings and secrets from the environment.
/// </summary>
[TestFixture]
public class LibreOfficeEnvironmentTests
{
    private static readonly string[] Secrets =
        ["Security__KeyRingCertificatePassword", "ConnectionStrings__Default", "Speech__ApiKey", "Dictor__DataRoot", "ASPNETCORE_ENVIRONMENT"];

    [Test]
    public void On_linux_only_home_path_and_language_stay()
    {
        var environment = Environment("HOME", "PATH", "LANG", "LANGUAGE", "LC_ALL", "LC_CTYPE", "USER", "TEMP");

        LibreOfficePreviewConverter.LimitEnvironment(environment, isWindows: false);

        environment.Keys.ShouldBe(["HOME", "PATH", "LANG", "LANGUAGE", "LC_ALL", "LC_CTYPE"], ignoreOrder: true);
    }

    [Test]
    public void On_windows_the_system_variables_stay_and_no_secret()
    {
        var environment = Environment("SystemRoot", "Path", "TEMP", "TMP", "APPDATA", "LOCALAPPDATA", "USERPROFILE", "ProgramData");

        LibreOfficePreviewConverter.LimitEnvironment(environment, isWindows: true);

        environment.Keys.ShouldBe(["SystemRoot", "Path", "TEMP", "TMP", "APPDATA", "LOCALAPPDATA", "USERPROFILE", "ProgramData"], ignoreOrder: true);
    }

    private static Dictionary<string, string?> Environment(params string[] system) =>
        system.Concat(Secrets).ToDictionary(name => name, string? (_) => "value");
}

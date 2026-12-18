// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Files;
using Klacks.Pennino.Api.Infrastructure.Security;
using Klacks.Pennino.Api.Presentation.Hosting;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// As a Windows service the API needs an absolute data root and absolute folder settings; a console start (development, tests) is never
/// checked. Messages name the setting, never its value.
/// </summary>
[TestFixture]
public class WindowsServiceStartCheckTests
{
    private const string AbsoluteRoot = @"C:\ProgramData\KlacksPennino\data";
    private const string RelativeValue = @"relative\secret-place";
    private const string AbsoluteCertificate = @"C:\ProgramData\KlacksPennino\config\keyring.pfx";

    [Test]
    public void A_console_start_is_never_checked()
    {
        WindowsServiceStartCheck.FindProblems(Configuration([]), secretsDirectory: null, isWindowsService: false).ShouldBeEmpty();
        WindowsServiceStartCheck.FindProblems(
            Configuration(new() { [PenninoDataRoot.Key] = RelativeValue }), secretsDirectory: null, isWindowsService: false).ShouldBeEmpty();
    }

    [Test]
    public void A_service_without_a_data_root_is_refused()
    {
        var problems = WindowsServiceStartCheck.FindProblems(
            Configuration(new() { [DataProtectionSetup.CertificatePathKey] = AbsoluteCertificate }), secretsDirectory: null, isWindowsService: true);

        problems.ShouldHaveSingleItem().ShouldContain(PenninoDataRoot.Key);
    }

    [Test]
    public void A_service_without_a_key_ring_certificate_is_refused()
    {
        var problems = WindowsServiceStartCheck.FindProblems(
            Configuration(new() { [PenninoDataRoot.Key] = AbsoluteRoot }), secretsDirectory: null, isWindowsService: true);

        problems.ShouldHaveSingleItem().ShouldContain(DataProtectionSetup.CertificatePathKey);
    }

    [Test]
    public void A_service_with_an_absolute_data_root_and_a_certificate_starts()
    {
        WindowsServiceStartCheck.FindProblems(
            Configuration(new() { [PenninoDataRoot.Key] = AbsoluteRoot, [DataProtectionSetup.CertificatePathKey] = AbsoluteCertificate }),
            secretsDirectory: null, isWindowsService: true).ShouldBeEmpty();
    }

    [TestCaseSource(nameof(PathKeys))]
    public void A_service_refuses_a_relative_folder_setting_and_names_only_the_key(string key)
    {
        var configuration = Configuration(new() { [PenninoDataRoot.Key] = AbsoluteRoot, [key] = RelativeValue });
        if (key == PenninoDataRoot.Key)
        {
            configuration = Configuration(new() { [key] = RelativeValue });
        }

        var problems = WindowsServiceStartCheck.FindProblems(configuration, secretsDirectory: null, isWindowsService: true);

        problems.ShouldContain(problem => problem.Contains(key));
        problems.ShouldAllBe(problem => !problem.Contains(RelativeValue));
    }

    [Test]
    public void A_service_refuses_a_relative_secrets_folder()
    {
        var configuration = Configuration(new() { [PenninoDataRoot.Key] = AbsoluteRoot, [DataProtectionSetup.CertificatePathKey] = AbsoluteCertificate });

        var problems = WindowsServiceStartCheck.FindProblems(configuration, secretsDirectory: RelativeValue, isWindowsService: true);

        problems.ShouldHaveSingleItem().ShouldContain(SecretFilesConfiguration.DirectoryVariable);
    }

    [Test]
    public void A_relative_secrets_folder_stops_a_service_before_it_is_read_but_not_a_console_start()
    {
        Should.Throw<InvalidOperationException>(() => WindowsServiceStartCheck.ThrowIfSecretsDirectoryRelative(RelativeValue, isWindowsService: true))
            .Message.ShouldContain(SecretFilesConfiguration.DirectoryVariable);
        Should.NotThrow(() => WindowsServiceStartCheck.ThrowIfSecretsDirectoryRelative(RelativeValue, isWindowsService: false));
        Should.NotThrow(() => WindowsServiceStartCheck.ThrowIfSecretsDirectoryRelative(null, isWindowsService: true));
    }

    [Test]
    public void The_refusal_is_an_exception_with_every_problem()
    {
        var configuration = Configuration(new() { [DataProtectionSetup.KeyRingPathKey] = RelativeValue });

        var exception = Should.Throw<InvalidOperationException>(() => WindowsServiceStartCheck.ThrowIfUnfit(configuration, secretsDirectory: null, isWindowsService: true));

        exception.Message.ShouldContain(PenninoDataRoot.Key);
        exception.Message.ShouldContain(DataProtectionSetup.KeyRingPathKey);
    }

    private static IEnumerable<string> PathKeys() => WindowsServiceStartCheck.PathKeys;

    private static IConfiguration Configuration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}

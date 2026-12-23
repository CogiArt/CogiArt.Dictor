// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Infrastructure.Files;
using CogiArt.Dictor.Api.Infrastructure.Security;
using CogiArt.Dictor.Api.Presentation.Hosting;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// As a Windows service the API needs an absolute data root and absolute folder settings; a console start (development, tests) is never
/// checked. Messages name the setting, never its value.
/// </summary>
[TestFixture]
public class WindowsServiceStartCheckTests
{
    private static readonly string AbsoluteRoot = Absolute("data");
    private const string RelativeValue = @"relative\secret-place";
    private static readonly string AbsoluteCertificate = Absolute("keyring.pfx");

    [Test]
    public void A_console_start_is_never_checked()
    {
        WindowsServiceStartCheck.FindProblems(Configuration([]), secretsDirectory: null, isWindowsService: false).ShouldBeEmpty();
        WindowsServiceStartCheck.FindProblems(
            Configuration(new() { [DictorDataRoot.Key] = RelativeValue }), secretsDirectory: null, isWindowsService: false).ShouldBeEmpty();
    }

    [Test]
    public void A_service_without_a_data_root_is_refused()
    {
        var problems = WindowsServiceStartCheck.FindProblems(
            Configuration(new() { [DataProtectionSetup.CertificatePathKey] = AbsoluteCertificate }), secretsDirectory: null, isWindowsService: true);

        problems.ShouldHaveSingleItem().ShouldContain(DictorDataRoot.Key);
    }

    [Test]
    public void A_service_without_a_key_ring_certificate_is_refused()
    {
        var problems = WindowsServiceStartCheck.FindProblems(
            Configuration(new() { [DictorDataRoot.Key] = AbsoluteRoot }), secretsDirectory: null, isWindowsService: true);

        problems.ShouldHaveSingleItem().ShouldContain(DataProtectionSetup.CertificatePathKey);
    }

    [Test]
    public void A_service_with_an_absolute_data_root_and_a_certificate_starts()
    {
        WindowsServiceStartCheck.FindProblems(
            Configuration(new() { [DictorDataRoot.Key] = AbsoluteRoot, [DataProtectionSetup.CertificatePathKey] = AbsoluteCertificate }),
            secretsDirectory: null, isWindowsService: true).ShouldBeEmpty();
    }

    [TestCaseSource(nameof(PathKeys))]
    public void A_service_refuses_a_relative_folder_setting_and_names_only_the_key(string key)
    {
        var configuration = Configuration(new() { [DictorDataRoot.Key] = AbsoluteRoot, [key] = RelativeValue });
        if (key == DictorDataRoot.Key)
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
        var configuration = Configuration(new() { [DictorDataRoot.Key] = AbsoluteRoot, [DataProtectionSetup.CertificatePathKey] = AbsoluteCertificate });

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

        exception.Message.ShouldContain(DictorDataRoot.Key);
        exception.Message.ShouldContain(DataProtectionSetup.KeyRingPathKey);
    }

    // Fully qualified on the system the tests run on: a drive path is relative on Linux.
    private static string Absolute(string name) => Path.Combine(Path.GetPathRoot(Path.GetTempPath())!, "CogiArtDictor", name);

    private static IEnumerable<string> PathKeys() => WindowsServiceStartCheck.PathKeys;

    private static IConfiguration Configuration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Documents;
using Klacks.Pennino.Api.Infrastructure.Files;
using Klacks.Pennino.Api.Infrastructure.Preview;
using Klacks.Pennino.Api.Infrastructure.Repositories;
using Klacks.Pennino.Api.Infrastructure.Security;
using Klacks.Pennino.Api.Presentation.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Klacks.Pennino.Tests.Files;

/// <summary>
/// The six local storage places follow <c>Pennino:DataRoot</c> under fixed names; without it they stay where they were
/// (<c>%LOCALAPPDATA%\Klacks.Pennino\…</c>), and a specific setting of a place still wins. Paths are only compared, never created, so no
/// test touches the owner's real folders.
/// </summary>
[TestFixture]
public class PenninoDataRootTests
{
    private static readonly string DataRoot = Path.Combine(Path.GetTempPath(), "pennino-data-root-never-created");
    private static readonly string Specific = Path.Combine(Path.GetTempPath(), "pennino-specific-never-created");
    private static readonly string DevelopmentRoot = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Klacks.Pennino");

    [Test]
    public void Without_a_setting_the_data_root_is_the_development_folder()
    {
        PenninoDataRoot.Resolve(null).ShouldBe(DevelopmentRoot);
        PenninoDataRoot.Resolve("  ").ShouldBe(DevelopmentRoot);
    }

    [Test]
    public void A_relative_data_root_is_made_absolute()
    {
        PenninoDataRoot.Resolve("relative-data").ShouldBe(Path.GetFullPath("relative-data"));
    }

    [Test]
    public void Without_any_setting_every_place_keeps_its_development_path()
    {
        var configuration = Configuration([]);

        DataProtectionSetup.ResolveKeyRingPath(configuration).ShouldBe(Path.Combine(DevelopmentRoot, "keyring"));
        InstanceSecret.ResolvePath(configuration).ShouldBe(Path.Combine(DevelopmentRoot, "instance-secret"));
        UploadTempSetup.ResolveFolder(configuration).ShouldBe(Path.Combine(DevelopmentRoot, "upload-temp"));
        FileStoreRoot(configuration).ShouldBe(Path.Combine(DevelopmentRoot, "files"));
        ProfilePath(configuration).ShouldBe(Path.Combine(DevelopmentRoot, "lo-profile"));
        WorkPath(configuration).ShouldBe(Path.Combine(DevelopmentRoot, "preview-work"));
    }

    [Test]
    public void With_a_data_root_every_place_lives_below_it()
    {
        var configuration = Configuration(new() { [PenninoDataRoot.Key] = DataRoot });

        DataProtectionSetup.ResolveKeyRingPath(configuration).ShouldBe(Path.Combine(DataRoot, PenninoDataRoot.KeyRingFolder));
        InstanceSecret.ResolvePath(configuration).ShouldBe(Path.Combine(DataRoot, PenninoDataRoot.InstanceSecretFile));
        UploadTempSetup.ResolveFolder(configuration).ShouldBe(Path.Combine(DataRoot, PenninoDataRoot.UploadTempFolder));
        FileStoreRoot(configuration).ShouldBe(Path.Combine(DataRoot, PenninoDataRoot.FilesFolder));
        ProfilePath(configuration).ShouldBe(Path.Combine(DataRoot, PenninoDataRoot.LibreOfficeProfileFolder));
        WorkPath(configuration).ShouldBe(Path.Combine(DataRoot, PenninoDataRoot.PreviewWorkFolder));
    }

    [Test]
    public void A_specific_setting_wins_over_the_data_root()
    {
        var configuration = Configuration(new()
        {
            [PenninoDataRoot.Key] = DataRoot,
            [DataProtectionSetup.KeyRingPathKey] = Specific,
            [InstanceSecret.PathKey] = Specific,
            [UploadTempSetup.PathKey] = Specific,
            [FileStoreSettings.RootKey] = Specific,
            ["Preview:ProfilePath"] = Specific,
            ["Preview:WorkPath"] = Specific,
        });

        DataProtectionSetup.ResolveKeyRingPath(configuration).ShouldBe(Specific);
        InstanceSecret.ResolvePath(configuration).ShouldBe(Specific);
        UploadTempSetup.ResolveFolder(configuration).ShouldBe(Specific);
        FileStoreRoot(configuration).ShouldBe(Specific);
        ProfilePath(configuration).ShouldBe(Specific);
        WorkPath(configuration).ShouldBe(Specific);
    }

    private static IConfiguration Configuration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private static string FileStoreRoot(IConfiguration configuration) =>
        new ServiceCollection().AddPenninoOrders(configuration).BuildServiceProvider()
            .GetRequiredService<IOptions<FileStoreSettings>>().Value.Root;

    private static string ProfilePath(IConfiguration configuration) => Preview(configuration).ProfilePath;

    private static string WorkPath(IConfiguration configuration) => Preview(configuration).WorkPath;

    private static PreviewSettings Preview(IConfiguration configuration) =>
        new ServiceCollection().AddPenninoDocuments(configuration).BuildServiceProvider()
            .GetRequiredService<IOptions<PreviewSettings>>().Value;
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Infrastructure.Documents;
using CogiArt.Dictor.Api.Infrastructure.Files;
using CogiArt.Dictor.Api.Infrastructure.Preview;
using CogiArt.Dictor.Api.Infrastructure.Repositories;
using CogiArt.Dictor.Api.Infrastructure.Security;
using CogiArt.Dictor.Api.Presentation.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace CogiArt.Dictor.Tests.Files;

/// <summary>
/// The six local storage places follow <c>Dictor:DataRoot</c> under fixed names; without it they stay where they were
/// (<c>%LOCALAPPDATA%\CogiArt.Dictor\…</c>), and a specific setting of a place still wins. Paths are only compared, never created, so no
/// test touches the owner's real folders.
/// </summary>
[TestFixture]
public class DictorDataRootTests
{
    private static readonly string DataRoot = Path.Combine(Path.GetTempPath(), "dictor-data-root-never-created");
    private static readonly string Specific = Path.Combine(Path.GetTempPath(), "dictor-specific-never-created");
    private static readonly string DevelopmentRoot = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CogiArt.Dictor");

    [Test]
    public void Without_a_setting_the_data_root_is_the_development_folder()
    {
        DictorDataRoot.Resolve(null).ShouldBe(DevelopmentRoot);
        DictorDataRoot.Resolve("  ").ShouldBe(DevelopmentRoot);
    }

    [Test]
    public void A_relative_data_root_is_made_absolute()
    {
        DictorDataRoot.Resolve("relative-data").ShouldBe(Path.GetFullPath("relative-data"));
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
        var configuration = Configuration(new() { [DictorDataRoot.Key] = DataRoot });

        DataProtectionSetup.ResolveKeyRingPath(configuration).ShouldBe(Path.Combine(DataRoot, DictorDataRoot.KeyRingFolder));
        InstanceSecret.ResolvePath(configuration).ShouldBe(Path.Combine(DataRoot, DictorDataRoot.InstanceSecretFile));
        UploadTempSetup.ResolveFolder(configuration).ShouldBe(Path.Combine(DataRoot, DictorDataRoot.UploadTempFolder));
        FileStoreRoot(configuration).ShouldBe(Path.Combine(DataRoot, DictorDataRoot.FilesFolder));
        ProfilePath(configuration).ShouldBe(Path.Combine(DataRoot, DictorDataRoot.LibreOfficeProfileFolder));
        WorkPath(configuration).ShouldBe(Path.Combine(DataRoot, DictorDataRoot.PreviewWorkFolder));
    }

    [Test]
    public void A_specific_setting_wins_over_the_data_root()
    {
        var configuration = Configuration(new()
        {
            [DictorDataRoot.Key] = DataRoot,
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
        new ServiceCollection().AddDictorOrders(configuration).BuildServiceProvider()
            .GetRequiredService<IOptions<FileStoreSettings>>().Value.Root;

    private static string ProfilePath(IConfiguration configuration) => Preview(configuration).ProfilePath;

    private static string WorkPath(IConfiguration configuration) => Preview(configuration).WorkPath;

    private static PreviewSettings Preview(IConfiguration configuration) =>
        new ServiceCollection().AddDictorDocuments(configuration).BuildServiceProvider()
            .GetRequiredService<IOptions<PreviewSettings>>().Value;
}

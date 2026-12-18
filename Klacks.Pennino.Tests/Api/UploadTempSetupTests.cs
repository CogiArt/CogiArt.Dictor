// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Presentation.Hosting;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// The start deletes only ASP.NET Core's left-over buffer files directly in the upload folder; any other file or folder there survives,
/// so a folder setting that points at real data loses nothing. A missing folder is created.
/// </summary>
[TestFixture]
public class UploadTempSetupTests
{
    private string _folder = null!;

    [SetUp]
    public void SetUp() => _folder = Path.Combine(Path.GetTempPath(), $"pennino-upload-setup-{Guid.NewGuid():N}");

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Test]
    public void Only_left_over_buffer_files_directly_in_the_folder_are_deleted()
    {
        var nested = Path.Combine(_folder, "keyring");
        Directory.CreateDirectory(nested);
        var buffer = Path.Combine(_folder, $"ASPNETCORE_{Guid.NewGuid()}.tmp");
        var other = Path.Combine(_folder, "draft.docx");
        var nestedBuffer = Path.Combine(nested, $"ASPNETCORE_{Guid.NewGuid()}.tmp");
        foreach (var file in new[] { buffer, other, nestedBuffer })
        {
            File.WriteAllText(file, "x");
        }

        UploadTempSetup.Prepare(Configuration(_folder)).ShouldBe(_folder);

        File.Exists(buffer).ShouldBeFalse();
        File.Exists(other).ShouldBeTrue();
        File.Exists(nestedBuffer).ShouldBeTrue();
        Environment.GetEnvironmentVariable(UploadTempSetup.TempVariable).ShouldBe(_folder);
    }

    [Test]
    public void A_missing_folder_is_created()
    {
        UploadTempSetup.Prepare(Configuration(_folder));

        Directory.Exists(_folder).ShouldBeTrue();
    }

    private static IConfiguration Configuration(string folder) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [UploadTempSetup.PathKey] = folder }).Build();
}

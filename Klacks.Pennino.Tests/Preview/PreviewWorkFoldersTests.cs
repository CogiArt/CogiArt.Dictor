// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Diagnostics;
using Klacks.Pennino.Api.Domain.Exceptions;
using Klacks.Pennino.Api.Infrastructure.Files;
using Klacks.Pennino.Api.Infrastructure.Preview;
using Shouldly;

namespace Klacks.Pennino.Tests.Preview;

/// <summary>
/// The preview work folders live below their own root; the sweep deletes only Pennino's own leftovers older than an hour and never
/// follows or deletes a link or junction, neither as a candidate, inside a leftover, nor as the work root.
/// </summary>
[TestFixture]
public class PreviewWorkFoldersTests
{
    private const string OwnName = PreviewWorkFolders.FolderPrefix + "0123456789abcdef0123456789abcdef";

    private static readonly DateTime LongAgo = DateTime.UtcNow.AddHours(-3);

    private string _root = string.Empty;
    private string _outside = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _root = PreviewTestFolders.NewRoot();
        _outside = PreviewTestFolders.NewRoot();
        Directory.CreateDirectory(_outside);
        File.WriteAllText(Path.Combine(_outside, "keep.txt"), "keep");
    }

    [TearDown]
    public void TearDown()
    {
        PreviewTestFolders.DeleteRoot(_root);
        PreviewTestFolders.DeleteRoot(_outside);
    }

    [Test]
    public void Without_a_setting_the_work_root_is_below_the_default_data_root()
    {
        var folders = PreviewTestFolders.WorkFolders(string.Empty);

        folders.Root.ShouldBe(Path.Combine(PenninoDataRoot.Resolve(null), PenninoDataRoot.PreviewWorkFolder));
    }

    [Test]
    public async Task A_created_folder_lies_below_the_work_root_with_the_own_name_and_is_deleted_again()
    {
        var folders = PreviewTestFolders.WorkFolders(_root);

        var folder = folders.Create();
        File.WriteAllText(Path.Combine(folder, "document.docx"), "x");

        Path.GetDirectoryName(folder).ShouldBe(_root);
        Path.GetFileName(folder).ShouldStartWith(PreviewWorkFolders.FolderPrefix);
        await folders.DeleteAsync(folder);
        Directory.Exists(folder).ShouldBeFalse();
    }

    [Test]
    public async Task A_locked_file_is_retried_until_it_is_released()
    {
        var folders = PreviewTestFolders.WorkFolders(_root);
        var folder = folders.Create();
        var file = Path.Combine(folder, "document.docx");
        var stream = new FileStream(file, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        _ = Task.Delay(500).ContinueWith(_ => stream.Dispose(), TaskScheduler.Default);

        await folders.DeleteAsync(folder);

        Directory.Exists(folder).ShouldBeFalse();
    }

    [Test]
    public void The_sweep_deletes_only_old_own_folders()
    {
        var old = Folder(OwnName, LongAgo);
        var young = Folder(PreviewWorkFolders.FolderPrefix + "fedcba9876543210fedcba9876543210", DateTime.UtcNow);
        var foreign = Folder("pennino-preview-notours", LongAgo);
        var upper = Folder(PreviewWorkFolders.FolderPrefix + "ABCDEFABCDEFABCDEFABCDEFABCDEFAB", LongAgo);
        var file = Path.Combine(_root, PreviewWorkFolders.FolderPrefix + "11111111111111111111111111111111");
        File.WriteAllText(file, "x");
        File.SetLastWriteTimeUtc(file, LongAgo);

        PreviewTestFolders.WorkFolders(_root).SweepStale().ShouldBe(1);

        Directory.Exists(old).ShouldBeFalse();
        Directory.Exists(young).ShouldBeTrue();
        Directory.Exists(foreign).ShouldBeTrue();
        Directory.Exists(upper).ShouldBeTrue();
        File.Exists(file).ShouldBeTrue();
    }

    [Test]
    public void The_sweep_without_a_work_root_does_nothing()
    {
        PreviewTestFolders.WorkFolders(_root).SweepStale().ShouldBe(0);
        Directory.Exists(_root).ShouldBeFalse();
    }

    [Test]
    public void The_sweep_never_deletes_through_a_junction_with_the_own_name()
    {
        Directory.CreateDirectory(_root);
        var junction = Path.Combine(_root, OwnName);
        CreateJunction(junction, _outside);
        Directory.SetLastWriteTimeUtc(_outside, LongAgo);

        PreviewTestFolders.WorkFolders(_root).SweepStale().ShouldBe(0);

        Directory.Exists(junction).ShouldBeTrue();
        File.Exists(Path.Combine(_outside, "keep.txt")).ShouldBeTrue();
    }

    [Test]
    public void A_junction_inside_a_leftover_is_removed_without_touching_its_target()
    {
        var old = Folder(OwnName, LongAgo);
        CreateJunction(Path.Combine(old, "link"), _outside);
        Directory.SetLastWriteTimeUtc(old, LongAgo);

        PreviewTestFolders.WorkFolders(_root).SweepStale().ShouldBe(1);

        Directory.Exists(old).ShouldBeFalse();
        File.Exists(Path.Combine(_outside, "keep.txt")).ShouldBeTrue();
    }

    [Test]
    public void A_work_root_that_is_a_junction_is_neither_swept_nor_written()
    {
        var old = Path.Combine(_outside, OwnName);
        Directory.CreateDirectory(old);
        Directory.SetLastWriteTimeUtc(old, LongAgo);
        CreateJunction(_root, _outside);
        var folders = PreviewTestFolders.WorkFolders(_root);

        folders.SweepStale().ShouldBe(0);
        Should.Throw<PreviewConversionException>(() => folders.Create());

        Directory.Exists(old).ShouldBeTrue();
        Directory.GetDirectories(_outside).ShouldBe([old]);
    }

    private string Folder(string name, DateTime lastWriteUtc)
    {
        var folder = Path.Combine(_root, name);
        Directory.CreateDirectory(folder);
        Directory.SetLastWriteTimeUtc(folder, lastWriteUtc);
        return folder;
    }

    private static void CreateJunction(string link, string target)
    {
        if (!OperatingSystem.IsWindows())
        {
            Directory.CreateSymbolicLink(link, target);
            return;
        }

        var start = new ProcessStartInfo("cmd.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
        foreach (var argument in new[] { "/c", "mklink", "/J", link, target })
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        process.WaitForExit();
        process.ExitCode.ShouldBe(0);
    }
}

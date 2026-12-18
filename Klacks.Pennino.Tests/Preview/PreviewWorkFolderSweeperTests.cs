// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Preview;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Klacks.Pennino.Tests.Preview;

/// <summary>
/// The sweeper removes stale preview work folders right after the start, without holding up the start itself.
/// </summary>
[TestFixture]
public class PreviewWorkFolderSweeperTests
{
    private const string StaleName = PreviewWorkFolders.FolderPrefix + "00000000000000000000000000000000";

    private string _root = string.Empty;

    [SetUp]
    public void SetUp() => _root = PreviewTestFolders.NewRoot();

    [TearDown]
    public void TearDown() => PreviewTestFolders.DeleteRoot(_root);

    [Test]
    public async Task The_start_sweeps_a_stale_folder()
    {
        var stale = Path.Combine(_root, StaleName);
        Directory.CreateDirectory(stale);
        Directory.SetLastWriteTimeUtc(stale, DateTime.UtcNow.AddHours(-2));
        using var sweeper = new PreviewWorkFolderSweeper(
            PreviewTestFolders.WorkFolders(_root), TimeProvider.System, NullLogger<PreviewWorkFolderSweeper>.Instance);

        await sweeper.StartAsync(CancellationToken.None);
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (Directory.Exists(stale) && DateTime.UtcNow < deadline)
        {
            await Task.Delay(20);
        }

        await sweeper.StopAsync(CancellationToken.None);
        Directory.Exists(stale).ShouldBeFalse();
    }
}

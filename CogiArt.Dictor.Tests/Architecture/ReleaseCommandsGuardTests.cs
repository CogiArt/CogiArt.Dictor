// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Hosting;
using Shouldly;

namespace CogiArt.Dictor.Tests.Architecture;

/// <summary>The server scripts ask a release only what its app.conf lists; a command Dictor does not handle starts a second server.</summary>
[TestFixture]
public class ReleaseCommandsGuardTests
{
    [Test]
    public void The_release_lists_exactly_the_commands_dictor_handles()
    {
        var conf = File.ReadAllText(Path.Combine(RepositoryPaths.RepositoryRoot(), "deploy", "app.conf"));

        KcReleaseCommandList.Problems(conf, RepositoryPaths.OwnApiSourceFiles().Select(File.ReadAllText).ToList()).ShouldBeEmpty();
    }

    [Test]
    public void Every_protected_value_goes_to_a_column_the_key_ring_check_finds() =>
        KcProtectedNameGuard.Problems(RepositoryPaths.OwnApiSourceFiles().ToDictionary(path => path, File.ReadAllText), []).ShouldBeEmpty();
}

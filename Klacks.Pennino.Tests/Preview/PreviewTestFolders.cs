// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Preview;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Klacks.Pennino.Tests.Preview;

/// <summary>
/// Builds preview converters and work folders whose work root is a temporary folder, so no test writes to or sweeps the owner's
/// <c>%LOCALAPPDATA%\Klacks.Pennino\preview-work</c>.
/// </summary>
internal static class PreviewTestFolders
{
    internal static string NewRoot() => Path.Combine(Path.GetTempPath(), $"pennino-preview-tests-{Guid.NewGuid():N}");

    internal static PreviewWorkFolders WorkFolders(string root) =>
        new(Options.Create(new PreviewSettings { WorkPath = root }), TimeProvider.System, NullLogger<PreviewWorkFolders>.Instance);

    internal static LibreOfficePreviewConverter Converter(string workRoot, string? sofficePath = null)
    {
        var settings = new PreviewSettings { WorkPath = workRoot };
        if (sofficePath is not null)
        {
            settings.SofficePath = sofficePath;
        }

        return new LibreOfficePreviewConverter(Options.Create(settings), WorkFolders(workRoot), NullLogger<LibreOfficePreviewConverter>.Instance);
    }

    internal static void DeleteRoot(string root)
    {
        var info = new DirectoryInfo(root);
        if (!info.Exists)
        {
            return;
        }

        if (info.LinkTarget is not null || info.Attributes.HasFlag(FileAttributes.ReparsePoint))
        {
            info.Delete();
            return;
        }

        PreviewWorkFolders.DeleteTree(info);
    }
}

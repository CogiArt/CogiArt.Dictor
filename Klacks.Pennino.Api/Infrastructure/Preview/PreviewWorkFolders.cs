// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.RegularExpressions;
using Klacks.Pennino.Api.Domain.Exceptions;
using Klacks.Pennino.Api.Infrastructure.Files;
using Microsoft.Extensions.Options;

namespace Klacks.Pennino.Api.Infrastructure.Preview;

/// <summary>
/// The work folders of the preview conversions: one fresh folder <c>pennino-preview-&lt;32 hex&gt;</c> per conversion below the work root
/// (<see cref="PreviewSettings.WorkPath"/>, by default <c>preview-work</c> below the data root). A folder is deleted after its conversion,
/// with a few retries because LibreOffice's child process may still hold a file for a moment after it was killed. Leftovers older than
/// <see cref="StaleAfter"/> are swept: only direct children of the work root with Pennino's own name, never a link or junction, and
/// nothing at all when the work root itself is one.
/// </summary>
/// <param name="settings">The preview settings with the resolved work root</param>
/// <param name="timeProvider">The clock that decides what is stale</param>
/// <param name="logger">Records folders that could not be deleted</param>
public sealed partial class PreviewWorkFolders(IOptions<PreviewSettings> settings, TimeProvider timeProvider, ILogger<PreviewWorkFolders> logger)
{
    public const string FolderPrefix = "pennino-preview-";

    public static readonly TimeSpan StaleAfter = TimeSpan.FromHours(1);

    private const int DeleteAttempts = 5;
    private static readonly TimeSpan DeleteRetryDelay = TimeSpan.FromMilliseconds(400);

    /// <summary>The work root: the configured folder (made absolute), else <c>preview-work</c> below the default data root.</summary>
    public string Root => PenninoDataRoot.PathOf(settings.Value.WorkPath, dataRoot: null, PenninoDataRoot.PreviewWorkFolder);

    /// <summary>Creates a fresh work folder below the work root and returns its path.</summary>
    /// <exception cref="PreviewConversionException">The work root is a link or junction, or the folder could not be created</exception>
    public string Create()
    {
        var root = Root;
        try
        {
            Directory.CreateDirectory(root);
            if (IsLink(new DirectoryInfo(root)))
            {
                throw new PreviewConversionException("The preview work root is a link or junction; Pennino does not write there.");
            }

            var folder = Path.Combine(root, FolderPrefix + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            return folder;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new PreviewConversionException("The preview work folder could not be created.", exception);
        }
    }

    /// <summary>Deletes one work folder, retrying a few times while a file in it is still locked; a failure is only logged.</summary>
    /// <param name="folder">A folder returned by <see cref="Create"/></param>
    public async Task DeleteAsync(string folder)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var info = new DirectoryInfo(folder);
                if (info.Exists)
                {
                    DeleteTree(info);
                }

                return;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                if (attempt >= DeleteAttempts)
                {
                    logger.LogWarning(exception, "The preview work folder {Folder} could not be deleted; the sweep removes it later.", folder);
                    return;
                }
            }

            await Task.Delay(DeleteRetryDelay, timeProvider);
        }
    }

    /// <summary>Deletes the leftover work folders older than <see cref="StaleAfter"/> and returns how many were deleted.</summary>
    public int SweepStale()
    {
        var root = new DirectoryInfo(Root);
        if (!root.Exists)
        {
            return 0;
        }

        if (IsLink(root))
        {
            logger.LogWarning("The preview work root is a link or junction; it is not swept.");
            return 0;
        }

        var limit = timeProvider.GetUtcNow().UtcDateTime - StaleAfter;
        var deleted = 0;
        foreach (var folder in root.EnumerateDirectories())
        {
            if (!OwnName().IsMatch(folder.Name) || IsLink(folder) || folder.LastWriteTimeUtc > limit)
            {
                continue;
            }

            try
            {
                DeleteTree(folder);
                deleted++;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(exception, "The leftover preview work folder {Folder} could not be deleted.", folder.FullName);
            }
        }

        return deleted;
    }

    /// <summary>
    /// Deletes a folder with everything in it; a link or junction inside is removed as a link, never followed (the recursive delete of
    /// .NET refuses some junctions with "access denied").
    /// </summary>
    /// <param name="folder">The folder to delete</param>
    internal static void DeleteTree(DirectoryInfo folder)
    {
        foreach (var entry in folder.EnumerateFileSystemInfos())
        {
            if (entry is DirectoryInfo directory && !IsLink(directory))
            {
                DeleteTree(directory);
            }
            else
            {
                entry.Delete();
            }
        }

        folder.Delete();
    }

    private static bool IsLink(FileSystemInfo entry) =>
        entry.Attributes.HasFlag(FileAttributes.ReparsePoint) || entry.LinkTarget is not null;

    [GeneratedRegex("^" + FolderPrefix + "[0-9a-f]{32}\\z", RegexOptions.CultureInvariant)]
    private static partial Regex OwnName();
}

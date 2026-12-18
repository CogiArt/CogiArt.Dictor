// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.RegularExpressions;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace Klacks.Pennino.Api.Infrastructure.Files;

/// <summary>
/// Keeps files in one folder on the local disk. The store makes every key itself (32 hex digits and <c>.docx</c>, <c>.pdf</c>, <c>.md</c>, <c>.txt</c>, <c>.xlsx</c> or <c>.pptx</c>);
/// a key of any other form is refused, so no path can leave the folder. A file is written to a temporary name first and then moved
/// into place, so a key never names half a file.
/// </summary>
/// <param name="settings">The folder (section <c>Files</c>)</param>
public sealed partial class LocalFileStore(IOptions<FileStoreSettings> settings) : IFileStore
{
    private const string ApplicationFolderName = "Klacks.Pennino";
    private const string FilesFolderName = "files";
    private const string KeyFormat = "N";
    private const string TemporarySuffix = ".tmp";

    private static readonly string[] AllowedExtensions = [FileExtensions.Docx, FileExtensions.Pdf, FileExtensions.Markdown, FileExtensions.Text, FileExtensions.Xlsx, FileExtensions.Pptx];

    private readonly string _root = ResolveRoot(settings.Value.Root);

    public async Task<string> SaveAsync(byte[] bytes, string extension, CancellationToken cancellationToken)
    {
        if (!AllowedExtensions.Contains(extension, StringComparer.Ordinal))
        {
            throw new ArgumentException($"The extension '{extension}' cannot be stored.", nameof(extension));
        }

        Directory.CreateDirectory(_root);
        var key = Guid.NewGuid().ToString(KeyFormat) + extension;
        var path = PathOf(key);
        var temporary = path + TemporarySuffix;
        await File.WriteAllBytesAsync(temporary, bytes, cancellationToken);
        File.Move(temporary, path);
        return key;
    }

    public Task<byte[]> ReadAsync(string storageKey, CancellationToken cancellationToken) =>
        File.ReadAllBytesAsync(PathOf(storageKey), cancellationToken);

    public void Delete(string storageKey)
    {
        var path = PathOf(storageKey);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private string PathOf(string storageKey)
    {
        if (!StorageKey().IsMatch(storageKey))
        {
            throw new ArgumentException("The storage key has an invalid form.", nameof(storageKey));
        }

        return Path.Combine(_root, storageKey);
    }

    private static string ResolveRoot(string configured) =>
        Path.GetFullPath(string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ApplicationFolderName, FilesFolderName)
            : configured);

    [GeneratedRegex(@"^[0-9a-f]{32}\.(docx|pdf|md|txt|xlsx|pptx)$", RegexOptions.CultureInvariant)]
    private static partial Regex StorageKey();
}

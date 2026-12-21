// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.IO.Compression;

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// Rewrites a package with every entry in the same order and with one fixed timestamp (<see cref="EntryTimestamp"/>), because the
/// packaging layer stamps entries with the wall clock. Same content in, same bytes out.
/// </summary>
internal static class DeterministicZip
{
    internal static readonly DateTimeOffset EntryTimestamp = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <param name="package">The bytes of a zip package</param>
    internal static byte[] Normalize(byte[] package)
    {
        using var output = new MemoryStream();
        using (var source = new ZipArchive(new MemoryStream(package, writable: false), ZipArchiveMode.Read))
        using (var target = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var entry in source.Entries)
            {
                var copy = target.CreateEntry(entry.FullName, CompressionLevel.Optimal);
                copy.LastWriteTime = EntryTimestamp;
                using var from = entry.Open();
                using var to = copy.Open();
                from.CopyTo(to);
            }
        }

        return output.ToArray();
    }
}

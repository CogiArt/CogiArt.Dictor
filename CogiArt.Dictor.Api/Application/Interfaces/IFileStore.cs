// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Interfaces;

/// <summary>
/// Keeps file bytes on disk under keys the store makes itself. A stored file is never changed.
/// </summary>
public interface IFileStore
{
    /// <param name="bytes">The bytes to keep</param>
    /// <param name="extension">The file extension with its dot, for example <c>.docx</c></param>
    /// <returns>The storage key of the new file</returns>
    Task<string> SaveAsync(byte[] bytes, string extension, CancellationToken cancellationToken);

    Task<byte[]> ReadAsync(string storageKey, CancellationToken cancellationToken);

    void Delete(string storageKey);
}

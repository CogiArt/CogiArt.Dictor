// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Files;

/// <summary>
/// Configuration of the file store (section <c>Files</c>): the folder of the stored drafts, previews, filings and attachments; empty means
/// <c>files</c> below the data root (<see cref="PenninoDataRoot"/>, by default <c>%LOCALAPPDATA%\Klacks.Pennino\files</c>).
/// </summary>
public sealed class FileStoreSettings
{
    public const string SectionName = "Files";
    public const string RootKey = SectionName + ":Root";

    public string Root { get; set; } = string.Empty;
}

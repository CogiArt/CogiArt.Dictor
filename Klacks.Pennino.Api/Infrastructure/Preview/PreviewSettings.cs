// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Preview;

/// <summary>
/// Configuration of the preview (section <c>Preview</c>): the path of LibreOffice's <c>soffice</c> and an optional profile folder
/// (default <c>lo-profile</c> below the data root, <see cref="Files.PenninoDataRoot"/>; by default <c>%LOCALAPPDATA%\Klacks.Pennino\lo-profile</c>),
/// which keeps Pennino apart from a LibreOffice the owner has open, and an optional folder for the work folders of the conversions
/// (default <c>preview-work</c> below the data root).
/// </summary>
public sealed class PreviewSettings
{
    public const string SectionName = "Preview";
    public const string DefaultSofficePath = @"C:\Program Files\LibreOffice\program\soffice.exe";

    public string SofficePath { get; set; } = DefaultSofficePath;

    public string ProfilePath { get; set; } = string.Empty;

    public string WorkPath { get; set; } = string.Empty;
}

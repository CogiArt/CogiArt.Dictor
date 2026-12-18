// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Files;

/// <summary>
/// The one folder below which Pennino keeps its local data: <see cref="Key"/> (an installation sets an absolute folder such as
/// <c>C:\ProgramData\KlacksPennino\data</c>) or, when it is not set, <c>%LOCALAPPDATA%\Klacks.Pennino</c> of the running account (the
/// development default). Six places live below it under fixed names: the key ring (<see cref="KeyRingFolder"/>), the instance secret
/// (<see cref="InstanceSecretFile"/>), the file store (<see cref="FilesFolder"/>), the upload buffer (<see cref="UploadTempFolder"/>),
/// LibreOffice's profile (<see cref="LibreOfficeProfileFolder"/>) and the preview work folders (<see cref="PreviewWorkFolder"/>). The specific setting of a place still wins over the data root.
/// </summary>
public static class PenninoDataRoot
{
    public const string Key = "Pennino:DataRoot";
    public const string KeyRingFolder = "keyring";
    public const string InstanceSecretFile = "instance-secret";
    public const string FilesFolder = "files";
    public const string UploadTempFolder = "upload-temp";
    public const string LibreOfficeProfileFolder = "lo-profile";
    public const string PreviewWorkFolder = "preview-work";

    private const string ApplicationFolderName = "Klacks.Pennino";

    /// <summary>The data root: the configured folder (made absolute), else the default below the local application data folder.</summary>
    /// <param name="configured">The value of <see cref="Key"/>; null or blank for the default</param>
    public static string Resolve(string? configured)
    {
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return Path.GetFullPath(configured);
        }

        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localData))
        {
            throw new InvalidOperationException(
                $"The local application data folder is not available; set {Key} to the data folder of the installation.");
        }

        return Path.Combine(localData, ApplicationFolderName);
    }

    /// <summary>The path of one place: its specific setting (made absolute) when set, else its fixed name below the data root.</summary>
    /// <param name="specific">The specific setting of the place, e.g. <c>Security:KeyRingPath</c>; null or blank when not set</param>
    /// <param name="dataRoot">The value of <see cref="Key"/>; null or blank for the default data root</param>
    /// <param name="entryName">The fixed name of the place below the data root</param>
    public static string PathOf(string? specific, string? dataRoot, string entryName) =>
        string.IsNullOrWhiteSpace(specific) ? Path.Combine(Resolve(dataRoot), entryName) : Path.GetFullPath(specific);

    /// <summary>The path of one place from the configuration.</summary>
    /// <param name="configuration">The application configuration</param>
    /// <param name="specificKey">The key of the place's specific setting</param>
    /// <param name="entryName">The fixed name of the place below the data root</param>
    public static string PathOf(IConfiguration configuration, string specificKey, string entryName) =>
        PathOf(configuration[specificKey], configuration[Key], entryName);
}

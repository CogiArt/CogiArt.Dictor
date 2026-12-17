// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Presentation.Hosting;

/// <summary>
/// Gives ASP.NET Core its own folder for buffering large form uploads (attachments over 64 KB are buffered to disk while the form is
/// read): <c>%LOCALAPPDATA%\Klacks.Pennino\upload-temp</c> unless <see cref="PathKey"/> names another one, instead of the shared
/// <c>%TEMP%</c>. The folder is emptied at every start, so buffers left behind by a crash do not stay. It must run before the first
/// request: ASP.NET Core reads the folder once, from the environment variable <see cref="TempVariable"/>.
/// </summary>
public static class UploadTempSetup
{
    public const string PathKey = "Files:UploadTempRoot";
    public const string TempVariable = "ASPNETCORE_TEMP";

    private const string ApplicationFolderName = "Klacks.Pennino";
    private const string FolderName = "upload-temp";

    /// <param name="configuration">Supplies the optional folder</param>
    /// <returns>The prepared folder</returns>
    public static string Prepare(IConfiguration configuration)
    {
        var folder = string.IsNullOrWhiteSpace(configuration[PathKey])
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ApplicationFolderName, FolderName)
            : Path.GetFullPath(configuration[PathKey]!);
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }

        Directory.CreateDirectory(folder);
        Environment.SetEnvironmentVariable(TempVariable, folder);
        return folder;
    }
}

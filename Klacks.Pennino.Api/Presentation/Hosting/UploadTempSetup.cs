// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Files;

namespace Klacks.Pennino.Api.Presentation.Hosting;

/// <summary>
/// Gives ASP.NET Core its own folder for buffering large form uploads (attachments over 64 KB are buffered to disk while the form is
/// read): <c>upload-temp</c> below the data root (<see cref="PenninoDataRoot"/>) unless <see cref="PathKey"/> names another one, instead of the shared
/// <c>%TEMP%</c>. At every start the buffer files left behind by a crash (<see cref="BufferFilePattern"/>, the names ASP.NET Core gives
/// them) are deleted, only those and only directly in the folder: a folder setting that points at a folder with other data (by mistake
/// or by a wrong installer value) never loses anything else. It must run before the first request: ASP.NET Core reads the folder once,
/// from the environment variable <see cref="TempVariable"/>.
/// </summary>
public static class UploadTempSetup
{
    public const string PathKey = "Files:UploadTempRoot";
    public const string TempVariable = "ASPNETCORE_TEMP";
    public const string BufferFilePattern = "ASPNETCORE_*.tmp";

    /// <param name="configuration">Supplies the optional folder</param>
    /// <returns>The prepared folder</returns>
    public static string Prepare(IConfiguration configuration)
    {
        var folder = ResolveFolder(configuration);
        Directory.CreateDirectory(folder);
        foreach (var leftOver in Directory.EnumerateFiles(folder, BufferFilePattern, SearchOption.TopDirectoryOnly))
        {
            File.Delete(leftOver);
        }

        Environment.SetEnvironmentVariable(TempVariable, folder);
        return folder;
    }

    /// <param name="configuration">Supplies <see cref="PathKey"/> and the data root</param>
    internal static string ResolveFolder(IConfiguration configuration) =>
        PenninoDataRoot.PathOf(configuration, PathKey, PenninoDataRoot.UploadTempFolder);
}

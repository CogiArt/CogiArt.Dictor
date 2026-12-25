// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Hosting;
using CogiArt.Dictor.Api.Infrastructure.Files;
using CogiArt.Dictor.Api.Infrastructure.Security;
using CogiArt.Dictor.Api.Presentation.Constants;

namespace CogiArt.Dictor.Api.Presentation.Hosting;

/// <summary>
/// Dictor's settings of the hosting area of CogiArt.Common. The session cookie is the only cookie the Origin rule counts as a sign-in (a
/// stray cookie of a cookie jar does not stop a tool without one). The permissions policy is left to the library's automatic choice (with
/// the speech area on it allows the microphone for the own page); Dictor's own security headers send the same value, and the app's header
/// always wins, so an answer carries exactly one. No extra origins: the shell's window loads the UI from the API's own address, its small
/// circle window talks to the shell only (IPC), so no Tauri origin ever writes to the API.
/// The local mode (default) serves this computer only. The server mode (<c>Dictor:Hosting:Mode=Server</c>) names the public https origin,
/// the key ring folder and the data folders, which the library checks before the start; it refuses every unsafe combination. A tool's
/// MCP route takes a bearer token only, so the Origin rule leaves it out.
/// In both modes <see cref="FrameOriginsKey"/> names the origins of a page that shows Dictor together with other apps; none by default.
/// </summary>
public static class DictorHostingSettings
{
    public const string DataRootPathName = "data";
    public const string FilesPathName = "files";
    public const string UploadTempPathName = "upload-temp";
    public const string FrameOriginsKey = "Dictor:Hosting:FrameOrigins";
    private const string SetupCodeFileName = "setup-code";

    /// <param name="hosting">The hosting options of CogiArt.Common, inside the AddCogiArtCommon callback</param>
    /// <param name="configuration">The application configuration</param>
    /// <param name="mcpRoute">The route of the MCP server</param>
    public static void Apply(KcHostingOptions hosting, IConfiguration configuration, string mcpRoute)
    {
        hosting.Mode = DictorHostingMode.Read(configuration);
        hosting.OriginRuleCookieNames = [SessionCookie.Name];
        hosting.FrameOrigins = configuration.GetSection(FrameOriginsKey).GetChildren()
            .Select(child => child.Value?.Trim())
            .Where(value => !string.IsNullOrEmpty(value))
            .Select(value => value!)
            .ToList();
        if (!hosting.IsServer)
        {
            return;
        }

        hosting.PublicOrigin = configuration[DictorHostingMode.PublicOriginKey];
        hosting.KeyRingPath = DataProtectionSetup.ResolveKeyRingPath(configuration);
        hosting.OriginRuleExemptPaths = [mcpRoute];
        hosting.DataPaths[DataRootPathName] = DictorDataRoot.Resolve(configuration[DictorDataRoot.Key]);
        hosting.DataPaths[FilesPathName] = DictorDataRoot.PathOf(configuration, FileStoreSettings.RootKey, DictorDataRoot.FilesFolder);
        hosting.DataPaths[UploadTempPathName] = UploadTempSetup.ResolveFolder(configuration);
    }

    /// <summary>The file the server mode writes its one-time setup code to; null in the local mode, which asks for no code.</summary>
    /// <param name="configuration">The application configuration</param>
    public static string? SetupCodeFile(IConfiguration configuration) =>
        DictorHostingMode.Read(configuration) == KcHostingMode.Server
            ? DictorDataRoot.PathOf(configuration, DictorHostingMode.SetupCodeFileKey, SetupCodeFileName)
            : null;
}

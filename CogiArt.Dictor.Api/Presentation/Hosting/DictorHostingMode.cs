// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Hosting;

namespace CogiArt.Dictor.Api.Presentation.Hosting;

/// <summary>
/// Reads how this installation is reached from <c>Dictor:Hosting:Mode</c>: <c>Local</c> (also when unset) for the owner's own
/// computer, <c>Server</c> for a Linux server behind a reverse proxy. Any other value stops the start, so a typo can never leave a
/// server in the local mode.
/// </summary>
public static class DictorHostingMode
{
    public const string ModeKey = "Dictor:Hosting:Mode";
    public const string PublicOriginKey = "Dictor:Hosting:PublicOrigin";
    public const string SetupCodeFileKey = "Dictor:Hosting:SetupCodeFile";
    public const string UnknownModeProblem = "Dictor:Hosting:Mode must be Local or Server.";

    /// <param name="configuration">The application configuration</param>
    public static KcHostingMode Read(IConfiguration configuration)
    {
        var value = configuration[ModeKey]?.Trim();
        if (string.IsNullOrEmpty(value) || string.Equals(value, nameof(KcHostingMode.Local), StringComparison.OrdinalIgnoreCase))
        {
            return KcHostingMode.Local;
        }

        return string.Equals(value, nameof(KcHostingMode.Server), StringComparison.OrdinalIgnoreCase)
            ? KcHostingMode.Server
            : throw new InvalidOperationException(UnknownModeProblem);
    }
}

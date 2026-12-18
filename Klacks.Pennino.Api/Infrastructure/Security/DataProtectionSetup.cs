// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Files;
using Microsoft.AspNetCore.DataProtection;

namespace Klacks.Pennino.Api.Infrastructure.Security;

/// <summary>
/// Configures the one Data Protection key ring of Pennino (application name <c>Klacks.Pennino</c>): it protects the session cookie
/// and encrypts stored secrets. The provider keys of the LLM area of Klacks.Common are protected through this registration under
/// <see cref="SecretPurpose"/>, the purpose Pennino used before the library took over its model settings.
/// </summary>
public static class DataProtectionSetup
{
    public const string KeyRingPathKey = "Security:KeyRingPath";
    public const string SecretPurpose = "Klacks.Pennino.Secrets.v1";

    private const string ApplicationName = "Klacks.Pennino";

    /// <summary>
    /// Registers the key ring in the folder from <c>Security:KeyRingPath</c>, or in <c>keyring</c> below the data root
    /// (<see cref="PenninoDataRoot"/>; by default <c>%LOCALAPPDATA%\Klacks.Pennino\keyring</c> of the current user). On Windows the keys are encrypted with DPAPI for the current user; on other systems the folder itself is the
    /// protection.
    /// </summary>
    /// <param name="services">The service collection that receives Data Protection</param>
    /// <param name="configuration">Application configuration; supplies the key ring folder</param>
    public static IServiceCollection AddPenninoDataProtection(this IServiceCollection services, IConfiguration configuration)
    {
        var builder = services.AddDataProtection()
            .SetApplicationName(ApplicationName)
            .PersistKeysToFileSystem(new DirectoryInfo(ResolveKeyRingPath(configuration)));

        if (OperatingSystem.IsWindows())
        {
            builder.ProtectKeysWithDpapi();
        }

        return services;
    }

    /// <param name="configuration">Supplies <c>Security:KeyRingPath</c> and the data root</param>
    internal static string ResolveKeyRingPath(IConfiguration configuration) =>
        PenninoDataRoot.PathOf(configuration, KeyRingPathKey, PenninoDataRoot.KeyRingFolder);
}

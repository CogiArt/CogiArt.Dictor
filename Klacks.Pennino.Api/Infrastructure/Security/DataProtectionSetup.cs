// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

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
    private const string KeyRingFolderName = "keyring";

    /// <summary>
    /// Registers the key ring in the folder from <c>Security:KeyRingPath</c>, or in <c>%LOCALAPPDATA%\Klacks.Pennino\keyring</c> of the
    /// current user. On Windows the keys are encrypted with DPAPI for the current user; on other systems the folder itself is the
    /// protection.
    /// </summary>
    /// <param name="services">The service collection that receives Data Protection</param>
    /// <param name="configuration">Application configuration; supplies the key ring folder</param>
    public static IServiceCollection AddPenninoDataProtection(this IServiceCollection services, IConfiguration configuration)
    {
        var builder = services.AddDataProtection()
            .SetApplicationName(ApplicationName)
            .PersistKeysToFileSystem(new DirectoryInfo(ResolveKeyRingPath(configuration[KeyRingPathKey])));

        if (OperatingSystem.IsWindows())
        {
            builder.ProtectKeysWithDpapi();
        }

        return services;
    }

    internal static string ResolveKeyRingPath(string? configuredPath)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            return configuredPath;
        }

        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localData))
        {
            throw new InvalidOperationException(
                $"The local application data folder is not available; set {KeyRingPathKey} to a folder outside the working copy.");
        }

        return Path.Combine(localData, ApplicationName, KeyRingFolderName);
    }
}

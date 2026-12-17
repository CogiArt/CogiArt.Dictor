// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

namespace Klacks.Pennino.Api.Infrastructure.Security;

/// <summary>
/// A random secret made at every start of the API and written, as lower-case hex, into a file only the current user can read
/// (<c>%LOCALAPPDATA%\Klacks.Pennino\instance-secret</c> unless <see cref="PathKey"/> names another file). The desktop shell reads the
/// file and asks the API to prove it knows the secret (HMAC-SHA256 of a random nonce of the shell), so a foreign program that took
/// the port first cannot pose as Pennino. On Windows the file gets an explicit access list for the current user only (inheritance
/// off); elsewhere the folder is the protection. The file is written to a temporary name and moved into place.
/// </summary>
/// <param name="configuration">Supplies the optional file path</param>
public sealed class InstanceSecret(IConfiguration configuration)
{
    public const string PathKey = "Security:InstanceSecretPath";
    public const int NonceBytes = 32;

    private const int SecretBytes = 32;
    private const string ApplicationFolderName = "Klacks.Pennino";
    private const string FileName = "instance-secret";
    private const string TemporarySuffix = ".tmp";
    private const int WriteBufferBytes = 4096;

    private readonly byte[] _secret = RandomNumberGenerator.GetBytes(SecretBytes);

    /// <summary>Writes the secret of this start into the file, replacing the one of an earlier start.</summary>
    public void Publish()
    {
        var path = ResolvePath(configuration[PathKey]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + TemporarySuffix;
        File.Delete(temporary);
        using (var stream = CreateUserOnly(temporary))
        {
            stream.Write(Encoding.ASCII.GetBytes(Convert.ToHexStringLower(_secret)));
        }

        File.Move(temporary, path, overwrite: true);
    }

    /// <param name="nonce">The random bytes the shell sent</param>
    /// <returns>The lower-case hex HMAC-SHA256 of the nonce under the secret</returns>
    public string Prove(byte[] nonce) => Convert.ToHexStringLower(HMACSHA256.HashData(_secret, nonce));

    internal static string ResolvePath(string? configured) =>
        string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ApplicationFolderName, FileName)
            : Path.GetFullPath(configured);

    private static FileStream CreateUserOnly(string path)
    {
        if (!OperatingSystem.IsWindows())
        {
            return new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        }

        var security = new FileSecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(
            WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl, AccessControlType.Allow));
        return new FileInfo(path).Create(FileMode.CreateNew, FileSystemRights.FullControl, FileShare.None, WriteBufferBytes, FileOptions.None, security);
    }
}

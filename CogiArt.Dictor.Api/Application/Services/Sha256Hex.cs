// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Security.Cryptography;
using CogiArt.Dictor.Api.Domain.Constants;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// The SHA-256 of file bytes as lower-case hex, and the comparison with a hash the owner sends back (any case, surrounding blanks
/// ignored).
/// </summary>
public static class Sha256Hex
{
    /// <param name="bytes">The file bytes</param>
    public static string Of(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    /// <param name="stored">The stored lower-case hex hash</param>
    /// <param name="given">The hash the owner sent</param>
    public static bool Matches(string stored, string? given)
    {
        var trimmed = given?.Trim();
        return trimmed is { Length: OrderLimits.Sha256HexLength }
            && string.Equals(stored, trimmed, StringComparison.OrdinalIgnoreCase);
    }
}

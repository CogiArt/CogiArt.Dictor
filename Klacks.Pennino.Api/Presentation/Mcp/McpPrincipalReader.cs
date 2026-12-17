// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Security.Claims;
using Klacks.Pennino.Api.Application.Mcp;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models;

namespace Klacks.Pennino.Api.Presentation.Mcp;

/// <summary>
/// Builds the principal of a signed-in MCP token and reads it back as the <see cref="McpCaller"/> of a tool call. Reading accepts only
/// a principal of the scheme <see cref="McpClaimTypes.Scheme"/> with a token id and an exact visibility name; anything else gives null
/// and the caller refuses the call.
/// </summary>
public static class McpPrincipalReader
{
    /// <param name="token">The active token the request signed in with</param>
    public static ClaimsPrincipal Create(McpAccessToken token) =>
        new(new ClaimsIdentity(
            [
                new Claim(McpClaimTypes.TokenId, token.Id.ToString(McpDefaults.TokenIdGuidFormat, CultureInfo.InvariantCulture)),
                new Claim(McpClaimTypes.Visibility, token.Visibility.ToString()),
                new Claim(McpClaimTypes.Label, token.Label),
                new Claim(McpClaimTypes.DisplaySuffix, token.DisplaySuffix),
            ],
            McpClaimTypes.Scheme));

    /// <param name="user">The principal of the request</param>
    public static McpCaller? Read(ClaimsPrincipal user)
    {
        if (user.Identity is not { IsAuthenticated: true, AuthenticationType: McpClaimTypes.Scheme }
            || !Guid.TryParseExact(user.FindFirstValue(McpClaimTypes.TokenId), McpDefaults.TokenIdGuidFormat, out var tokenId)
            || !TryVisibility(user.FindFirstValue(McpClaimTypes.Visibility), out var visibility))
        {
            return null;
        }

        return new McpCaller(
            tokenId,
            visibility,
            new ToolOrigin(
                tokenId, user.FindFirstValue(McpClaimTypes.Label) ?? string.Empty, user.FindFirstValue(McpClaimTypes.DisplaySuffix) ?? string.Empty));
    }

    private static bool TryVisibility(string? value, out McpVisibility visibility)
    {
        foreach (var candidate in Enum.GetValues<McpVisibility>())
        {
            if (string.Equals(candidate.ToString(), value, StringComparison.Ordinal))
            {
                visibility = candidate;
                return true;
            }
        }

        visibility = default;
        return false;
    }
}

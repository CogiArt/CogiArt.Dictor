// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// One MCP access token as the settings list shows it. It never carries the token or its hash.
/// </summary>
/// <param name="Id">The token id</param>
/// <param name="Label">The owner's name for the token</param>
/// <param name="DisplaySuffix">The last four characters of the token string</param>
/// <param name="Visibility">Which orders the token may see</param>
/// <param name="State">Active, expired or revoked</param>
/// <param name="CreatedUtc">When the token was created</param>
/// <param name="LastUsedUtc">When it was last used, null when never</param>
/// <param name="ExpiresUtc">When it stops working</param>
/// <param name="RevokedUtc">When the owner revoked it, null when not</param>
public sealed record McpTokenSummary(
    Guid Id,
    string Label,
    string DisplaySuffix,
    McpVisibility Visibility,
    McpTokenState State,
    DateTime CreatedUtc,
    DateTime? LastUsedUtc,
    DateTime ExpiresUtc,
    DateTime? RevokedUtc);

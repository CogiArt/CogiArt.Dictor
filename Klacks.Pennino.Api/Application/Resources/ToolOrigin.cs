// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The external AI tool an owner text came from over MCP: the token it signed in with, the token's label and its last four characters
/// as they are at the time of writing. Stored on the owner message as the origin marker.
/// </summary>
/// <param name="TokenId">The id of the MCP access token</param>
/// <param name="Label">The owner's name for the token, for example "Claude Code"</param>
/// <param name="DisplaySuffix">The last four characters of the token string</param>
public sealed record ToolOrigin(Guid TokenId, string Label, string DisplaySuffix);

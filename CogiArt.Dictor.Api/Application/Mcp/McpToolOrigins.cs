// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Mcp.Auth;
using CogiArt.Common.Api.Mcp.Tokens;
using CogiArt.Dictor.Api.Application.Resources;

namespace CogiArt.Dictor.Api.Application.Mcp;

/// <summary>
/// Reads the origin marker of a signed-in token (its id, label and last four characters) from the library's token store, because the
/// library's caller carries only the id, the owner and the scope. Null when the token of this owner is no longer in the store.
/// </summary>
/// <param name="tokens">The library's token store</param>
public sealed class McpToolOrigins(IMcpTokenRepository tokens)
{
    /// <param name="caller">The signed-in token</param>
    public async Task<ToolOrigin?> ForAsync(McpCaller caller, CancellationToken cancellationToken)
    {
        var tokenId = caller.TokenId;
        var ownerId = caller.OwnerId;
        var found = await tokens.ListAsync(token => token.Id == tokenId && token.OwnerId == ownerId, 1, cancellationToken);
        return found.Count == 1 ? new ToolOrigin(found[0].Id, found[0].Label, found[0].DisplaySuffix) : null;
    }
}

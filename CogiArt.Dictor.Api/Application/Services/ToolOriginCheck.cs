// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Mcp.Tokens;
using CogiArt.Dictor.Api.Application.Resources;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Checks, right before a round written by an external AI tool is stored or answered, that the tool's MCP token is still active in the
/// library's token store. A round without an origin marker (the owner's own text) always passes. A revoked or expired token makes the
/// caller drop the round.
/// </summary>
/// <param name="tokens">The library's token store</param>
/// <param name="time">The moment the state is taken at</param>
public sealed class ToolOriginCheck(IMcpTokenRepository tokens, TimeProvider time)
{
    /// <param name="via">The origin marker of the round; null for the owner's own text</param>
    public async Task<bool> IsStillAllowedAsync(ToolOrigin? via, CancellationToken cancellationToken) =>
        via is null || await IsActiveAsync(via.TokenId, cancellationToken);

    /// <param name="tokenId">The token of the tool</param>
    public Task<bool> IsActiveAsync(Guid tokenId, CancellationToken cancellationToken) =>
        tokens.IsActiveAsync(tokenId, time.GetUtcNow().UtcDateTime, cancellationToken);
}

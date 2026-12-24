// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Linq.Expressions;
using CogiArt.Common.Api.Mcp.Tokens;

namespace CogiArt.Dictor.Tests.Mcp;

/// <summary>
/// A token store of the library's MCP area for unit tests: one token (the given one) that is active or not; it answers the state and
/// lists that token, every other call fails.
/// </summary>
/// <param name="token">The one stored token</param>
/// <param name="active">The state the token has</param>
internal sealed class FixedStateTokenRepository(McpAccessToken token, bool active) : IMcpTokenRepository
{
    public Task<bool> IsActiveAsync(Guid id, DateTime nowUtc, CancellationToken cancellationToken) => Task.FromResult(active && id == token.Id);

    public Task<IReadOnlyList<McpAccessToken>> ListAsync(
        Expression<Func<McpAccessToken, bool>> visible, int limit, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<McpAccessToken>>(new[] { token }.Where(visible.Compile()).Take(limit).ToList());

    public Task<bool> AddWithinLimitAsync(McpAccessToken added, int maxActive, DateTime nowUtc, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<McpAccessToken?> FindActiveByHashAsync(string tokenHash, DateTime nowUtc, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<McpAccessToken?> FindIssuedForAsync(string issuedFor, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<McpAppTokenIssue> IssueForAppAsync(
        McpAccessToken issued, bool again, int maxActive, DateTime nowUtc, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task DenyAppAsync(McpAccessToken revoked, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<bool> KnowsAppTokensAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<int> RevokeAllIssuedAsync(IReadOnlyList<McpAccessToken> revoked, DateTime revokedUtc, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<bool> OfferRenewalAsync(
        Guid id, string issuedFor, string? scope, string renewalHash, string renewalSuffix, DateTime renewalExpiresUtc, DateTime nowUtc,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<bool> TakeOverRenewalAsync(Guid id, string renewalHash, DateTime nowUtc, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task TouchLastUsedAsync(Guid id, DateTime usedUtc, DateTime touchedBeforeUtc, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<bool> RevokeAsync(
        Guid id, Expression<Func<McpAccessToken, bool>> visible, DateTime revokedUtc, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<int> RevokeAllForOwnerAsync(int ownerId, DateTime revokedUtc, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<int> DeleteEndedBeforeAsync(DateTime cutoffUtc, CancellationToken cancellationToken) => throw new NotSupportedException();
}

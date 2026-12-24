// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using CogiArt.Common.Api.Mcp.Tokens;
using CogiArt.Dictor.Api.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// The library's real token store with a counter of the lookups by hash, to prove that a request was refused before the sign-in looked
/// anything up.
/// </summary>
/// <param name="inner">The real store</param>
/// <param name="lookups">Counts every lookup by hash</param>
internal sealed class CountingTokenRepository(IMcpTokenRepository inner, StrongBox<int> lookups) : IMcpTokenRepository
{
    internal static Action<IServiceCollection> Register(StrongBox<int> lookups) => services =>
    {
        services.RemoveAll<IMcpTokenRepository>();
        services.AddScoped<McpTokenRepository<DictorDbContext>>();
        services.AddScoped<IMcpTokenRepository>(provider =>
            new CountingTokenRepository(provider.GetRequiredService<McpTokenRepository<DictorDbContext>>(), lookups));
    };

    public Task<McpAccessToken?> FindActiveByHashAsync(string tokenHash, DateTime nowUtc, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref lookups.Value);
        return inner.FindActiveByHashAsync(tokenHash, nowUtc, cancellationToken);
    }

    public Task<bool> AddWithinLimitAsync(McpAccessToken token, int maxActive, DateTime nowUtc, CancellationToken cancellationToken) =>
        inner.AddWithinLimitAsync(token, maxActive, nowUtc, cancellationToken);

    public Task<McpAccessToken?> FindIssuedForAsync(string issuedFor, CancellationToken cancellationToken) =>
        inner.FindIssuedForAsync(issuedFor, cancellationToken);

    public Task<McpAppTokenIssue> IssueForAppAsync(
        McpAccessToken token, bool again, int maxActive, DateTime nowUtc, CancellationToken cancellationToken) =>
        inner.IssueForAppAsync(token, again, maxActive, nowUtc, cancellationToken);

    public Task DenyAppAsync(McpAccessToken revoked, CancellationToken cancellationToken) => inner.DenyAppAsync(revoked, cancellationToken);

    public Task<bool> KnowsAppTokensAsync(CancellationToken cancellationToken) => inner.KnowsAppTokensAsync(cancellationToken);

    public Task<int> RevokeAllIssuedAsync(IReadOnlyList<McpAccessToken> revoked, DateTime revokedUtc, CancellationToken cancellationToken) =>
        inner.RevokeAllIssuedAsync(revoked, revokedUtc, cancellationToken);

    public Task<bool> OfferRenewalAsync(
        Guid id, string issuedFor, string? scope, string renewalHash, string renewalSuffix, DateTime renewalExpiresUtc, DateTime nowUtc,
        CancellationToken cancellationToken) =>
        inner.OfferRenewalAsync(id, issuedFor, scope, renewalHash, renewalSuffix, renewalExpiresUtc, nowUtc, cancellationToken);

    public Task<bool> TakeOverRenewalAsync(Guid id, string renewalHash, DateTime nowUtc, CancellationToken cancellationToken) =>
        inner.TakeOverRenewalAsync(id, renewalHash, nowUtc, cancellationToken);

    public Task<bool> IsActiveAsync(Guid id, DateTime nowUtc, CancellationToken cancellationToken) => inner.IsActiveAsync(id, nowUtc, cancellationToken);

    public Task TouchLastUsedAsync(Guid id, DateTime usedUtc, DateTime touchedBeforeUtc, CancellationToken cancellationToken) =>
        inner.TouchLastUsedAsync(id, usedUtc, touchedBeforeUtc, cancellationToken);

    public Task<IReadOnlyList<McpAccessToken>> ListAsync(
        Expression<Func<McpAccessToken, bool>> visible, int limit, CancellationToken cancellationToken) =>
        inner.ListAsync(visible, limit, cancellationToken);

    public Task<bool> RevokeAsync(
        Guid id, Expression<Func<McpAccessToken, bool>> visible, DateTime revokedUtc, CancellationToken cancellationToken) =>
        inner.RevokeAsync(id, visible, revokedUtc, cancellationToken);

    public Task<int> RevokeAllForOwnerAsync(int ownerId, DateTime revokedUtc, CancellationToken cancellationToken) =>
        inner.RevokeAllForOwnerAsync(ownerId, revokedUtc, cancellationToken);

    public Task<int> DeleteEndedBeforeAsync(DateTime cutoffUtc, CancellationToken cancellationToken) =>
        inner.DeleteEndedBeforeAsync(cutoffUtc, cancellationToken);
}

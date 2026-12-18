// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Klacks.Common.Api.Mcp.Tokens;
using Klacks.Pennino.Api.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Klacks.Pennino.Tests.Api;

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
        services.AddScoped<McpTokenRepository<PenninoDbContext>>();
        services.AddScoped<IMcpTokenRepository>(provider =>
            new CountingTokenRepository(provider.GetRequiredService<McpTokenRepository<PenninoDbContext>>(), lookups));
    };

    public Task<McpAccessToken?> FindActiveByHashAsync(string tokenHash, DateTime nowUtc, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref lookups.Value);
        return inner.FindActiveByHashAsync(tokenHash, nowUtc, cancellationToken);
    }

    public Task<bool> AddWithinLimitAsync(McpAccessToken token, int maxActive, DateTime nowUtc, CancellationToken cancellationToken) =>
        inner.AddWithinLimitAsync(token, maxActive, nowUtc, cancellationToken);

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

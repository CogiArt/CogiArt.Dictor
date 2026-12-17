// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Models;

namespace Klacks.Pennino.Tests.Mcp;

/// <summary>
/// A token store for unit tests that only answers whether a token is active, always with the given state; every other call fails.
/// </summary>
/// <param name="active">The state every token has</param>
internal sealed class FixedStateTokenRepository(bool active) : IMcpTokenRepository
{
    public Task<bool> IsActiveAsync(Guid id, DateTime nowUtc, CancellationToken cancellationToken) => Task.FromResult(active);

    public Task<bool> AddWithinLimitAsync(McpAccessToken token, int maxActive, DateTime nowUtc, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<McpAccessToken?> FindActiveByHashAsync(string tokenHash, DateTime nowUtc, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task TouchLastUsedAsync(Guid id, DateTime usedUtc, DateTime touchedBeforeUtc, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<McpAccessToken>> ListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<bool> RevokeAsync(Guid id, DateTime revokedUtc, CancellationToken cancellationToken) => throw new NotSupportedException();
}

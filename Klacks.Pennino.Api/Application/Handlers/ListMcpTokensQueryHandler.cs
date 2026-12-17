// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Lists the MCP access tokens with their state at this moment.
/// </summary>
/// <param name="tokens">Reads the tokens</param>
/// <param name="time">The moment the state is taken at</param>
public sealed class ListMcpTokensQueryHandler(IMcpTokenRepository tokens, TimeProvider time)
    : IRequestHandler<ListMcpTokensQuery, IReadOnlyList<McpTokenSummary>>
{
    public async Task<IReadOnlyList<McpTokenSummary>> Handle(ListMcpTokensQuery request, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow().UtcDateTime;
        return (await tokens.ListAsync(cancellationToken))
            .Select(token => new McpTokenSummary(
                token.Id,
                token.Label,
                token.DisplaySuffix,
                token.Visibility,
                token.StateAt(now),
                token.CreatedUtc,
                token.LastUsedUtc,
                token.ExpiresUtc,
                token.RevokedUtc))
            .ToList();
    }
}

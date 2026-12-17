// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Mcp;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Revokes an MCP access token. The sign-in checks the revocation on every request, so it takes effect on the next one. After the
/// revocation is stored, every running writing job of the token is cancelled; a round that got past the cancellation is still refused
/// by the token check right before its save, and a call already waiting for its job answers tokenRevoked instead of the draft.
/// </summary>
/// <param name="tokens">Writes the revocation</param>
/// <param name="time">Names the time of the revocation</param>
/// <param name="jobs">The running writing jobs, cancelled for the revoked token</param>
public sealed class RevokeMcpTokenCommandHandler(IMcpTokenRepository tokens, TimeProvider time, McpWritingJobs jobs)
    : IRequestHandler<RevokeMcpTokenCommand, bool>
{
    public async Task<bool> Handle(RevokeMcpTokenCommand request, CancellationToken cancellationToken)
    {
        var found = await tokens.RevokeAsync(request.TokenId, time.GetUtcNow().UtcDateTime, cancellationToken);
        if (found)
        {
            jobs.CancelFor(request.TokenId);
        }

        return found;
    }
}

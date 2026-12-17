// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Revokes an MCP access token. The sign-in checks the revocation on every request, so it takes effect on the next one.
/// </summary>
/// <param name="tokens">Writes the revocation</param>
/// <param name="time">Names the time of the revocation</param>
public sealed class RevokeMcpTokenCommandHandler(IMcpTokenRepository tokens, TimeProvider time) : IRequestHandler<RevokeMcpTokenCommand, bool>
{
    public Task<bool> Handle(RevokeMcpTokenCommand request, CancellationToken cancellationToken) =>
        tokens.RevokeAsync(request.TokenId, time.GetUtcNow().UtcDateTime, cancellationToken);
}

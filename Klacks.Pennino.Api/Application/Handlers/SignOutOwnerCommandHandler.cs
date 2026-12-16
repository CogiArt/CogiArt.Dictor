// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Signs this browser out: the session of the request is revoked on the server, so a copied cookie cannot outlive the sign-out.
/// </summary>
/// <param name="sessions">Revokes the session</param>
/// <param name="time">The time of the revocation</param>
/// <param name="logger">Logs the outcome kind only</param>
public sealed class SignOutOwnerCommandHandler(
    IOwnerSessionRepository sessions, TimeProvider time, ILogger<SignOutOwnerCommandHandler> logger) : IRequestHandler<SignOutOwnerCommand, Unit>
{
    public async Task<Unit> Handle(SignOutOwnerCommand request, CancellationToken cancellationToken)
    {
        if (await sessions.RevokeAsync(request.SessionId, time.GetUtcNow().UtcDateTime, cancellationToken))
        {
            logger.LogInformation("Owner signed out on this browser");
        }

        return Unit.Value;
    }
}

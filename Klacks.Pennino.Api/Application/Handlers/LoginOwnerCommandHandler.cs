// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Signs the owner in with the password alone (local mode only; the API listens on loopback). A correct password in an old hash
/// format is re-hashed first; the session is opened only while the hash the password was checked against is still stored. A sign-in
/// that came with a still valid cookie ends that cookie's session. The <see cref="LoginBrake"/> is asked first: while it locks, the
/// sign-in is refused as Braked without checking the password; a wrong password counts, a successful sign-in clears it.
/// </summary>
/// <param name="repository">Reads the owner row, saves a re-hash</param>
/// <param name="hasher">Checks the password</param>
/// <param name="sessions">Opens the session</param>
/// <param name="brake">The sign-in brake of this process</param>
/// <param name="logger">Logs the outcome kind only</param>
public sealed class LoginOwnerCommandHandler(
    IOwnerAccountRepository repository,
    IOwnerPasswordHasher hasher,
    OwnerSessionIssuer sessions,
    LoginBrake brake,
    ILogger<LoginOwnerCommandHandler> logger) : IRequestHandler<LoginOwnerCommand, OwnerLoginOutcome>
{
    private static readonly OwnerLoginOutcome Refused = new(OwnerLoginResult.WrongPassword, null);

    public async Task<OwnerLoginOutcome> Handle(LoginOwnerCommand request, CancellationToken cancellationToken)
    {
        if (brake.RemainingLock() is { } remaining)
        {
            return new OwnerLoginOutcome(OwnerLoginResult.Braked, null, remaining);
        }

        var owner = await repository.FindAsync(cancellationToken);
        if (owner is null)
        {
            return new OwnerLoginOutcome(OwnerLoginResult.SetupRequired, null);
        }

        var check = hasher.Verify(owner.PasswordHash, request.Password);
        if (check == OwnerPasswordCheck.Wrong)
        {
            var locked = brake.CountFailure();
            logger.LogWarning("Owner sign-in refused: wrong password (brake {Seconds} s)", locked?.TotalSeconds ?? 0);
            return Refused;
        }

        var verifiedHash = owner.PasswordHash;
        if (check == OwnerPasswordCheck.CorrectRehashNeeded)
        {
            var rehashed = hasher.Hash(request.Password);
            if (await repository.SavePasswordHashAsync(verifiedHash, rehashed, cancellationToken))
            {
                verifiedHash = rehashed;
            }
        }

        var opened = await sessions.OpenAsync(verifiedHash, request.ReplacedSessionId, cancellationToken);
        if (opened is null)
        {
            logger.LogWarning("Owner sign-in refused: the password changed meanwhile");
            return Refused;
        }

        brake.Clear();
        logger.LogInformation("Owner signed in");
        return new OwnerLoginOutcome(OwnerLoginResult.SignedIn, opened.PlainToken);
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Models;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Creates the owner on first start, only while none exists, and opens the first session. The password is hashed before it reaches
/// the repository; a second setup (also one that lost a race) stores nothing.
/// </summary>
/// <param name="repository">Stores the owner row</param>
/// <param name="hasher">Hashes the password</param>
/// <param name="time">The creation time</param>
/// <param name="sessions">Opens the first session</param>
/// <param name="logger">Logs the outcome kind only</param>
public sealed class SetupOwnerCommandHandler(
    IOwnerAccountRepository repository,
    IOwnerPasswordHasher hasher,
    TimeProvider time,
    OwnerSessionIssuer sessions,
    ILogger<SetupOwnerCommandHandler> logger) : IRequestHandler<SetupOwnerCommand, SetupOwnerOutcome>
{
    public async Task<SetupOwnerOutcome> Handle(SetupOwnerCommand request, CancellationToken cancellationToken)
    {
        if (await repository.FindAsync(cancellationToken) is not null)
        {
            return new SetupOwnerOutcome(SetupOwnerResult.AlreadyExists, null);
        }

        var now = time.GetUtcNow().UtcDateTime;
        var owner = new OwnerAccount
        {
            Id = SingleRowIds.OwnerAccount,
            PasswordHash = hasher.Hash(request.Password),
            CreatedUtc = now,
            PasswordChangedUtc = now,
        };
        if (!await repository.TryAddAsync(owner, cancellationToken))
        {
            return new SetupOwnerOutcome(SetupOwnerResult.AlreadyExists, null);
        }

        logger.LogInformation("Owner created");
        var opened = await sessions.OpenAsync(owner.PasswordHash, null, cancellationToken);
        return new SetupOwnerOutcome(SetupOwnerResult.Created, opened?.PlainToken);
    }
}

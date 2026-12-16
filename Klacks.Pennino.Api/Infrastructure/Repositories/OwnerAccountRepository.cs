// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Models;
using Klacks.Pennino.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Klacks.Pennino.Api.Infrastructure.Repositories;

/// <summary>
/// Stores the single owner row. The fixed primary key turns a second insert into a unique violation, which is reported as false.
/// </summary>
/// <param name="context">Database context of the current scope</param>
public sealed class OwnerAccountRepository(PenninoDbContext context) : IOwnerAccountRepository
{
    public Task<OwnerAccount?> FindAsync(CancellationToken cancellationToken) =>
        context.OwnerAccounts.AsNoTracking().FirstOrDefaultAsync(owner => owner.Id == SingleRowIds.OwnerAccount, cancellationToken);

    public async Task<bool> TryAddAsync(OwnerAccount owner, CancellationToken cancellationToken)
    {
        if (await context.OwnerAccounts.AnyAsync(cancellationToken))
        {
            return false;
        }

        var entry = context.OwnerAccounts.Add(owner);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            entry.State = EntityState.Detached;
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            entry.State = EntityState.Detached;
            return false;
        }
    }

    public async Task<bool> SavePasswordHashAsync(string verifiedPasswordHash, string passwordHash, CancellationToken cancellationToken) =>
        await context.OwnerAccounts
            .Where(owner => owner.Id == SingleRowIds.OwnerAccount && owner.PasswordHash == verifiedPasswordHash)
            .ExecuteUpdateAsync(setters => setters.SetProperty(owner => owner.PasswordHash, passwordHash), cancellationToken) == 1;
}

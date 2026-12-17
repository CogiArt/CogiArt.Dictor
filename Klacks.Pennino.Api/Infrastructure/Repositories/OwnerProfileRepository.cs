// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Models;
using Klacks.Pennino.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Klacks.Pennino.Api.Infrastructure.Repositories;

/// <summary>
/// Stores the one row of the owner's details (fixed id). Without a row the details are empty in the default language.
/// </summary>
/// <param name="context">Database context of the current scope</param>
public sealed class OwnerProfileRepository(PenninoDbContext context) : IOwnerProfileRepository
{
    public async Task<OwnerProfile> GetAsync(CancellationToken cancellationToken) =>
        await context.OwnerProfiles.AsNoTracking().FirstOrDefaultAsync(profile => profile.Id == SingleRowIds.OwnerProfile, cancellationToken)
        ?? new OwnerProfile { Id = SingleRowIds.OwnerProfile, Language = DocumentLanguages.Default };

    public async Task SaveAsync(OwnerProfile profile, CancellationToken cancellationToken)
    {
        var stored = await context.OwnerProfiles.FirstOrDefaultAsync(row => row.Id == SingleRowIds.OwnerProfile, cancellationToken);
        if (stored is null)
        {
            context.OwnerProfiles.Add(profile);
        }
        else
        {
            context.Entry(stored).CurrentValues.SetValues(profile);
        }

        await context.SaveChangesAsync(cancellationToken);
        context.ChangeTracker.Clear();
    }
}

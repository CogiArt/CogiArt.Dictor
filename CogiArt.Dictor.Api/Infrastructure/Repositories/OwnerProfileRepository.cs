// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Domain.Models;
using CogiArt.Dictor.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CogiArt.Dictor.Api.Infrastructure.Repositories;

/// <summary>
/// Stores the one row of the owner's details (fixed id). Without a row the details are empty in the default language.
/// </summary>
/// <param name="context">Database context of the current scope</param>
public sealed class OwnerProfileRepository(DictorDbContext context) : IOwnerProfileRepository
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

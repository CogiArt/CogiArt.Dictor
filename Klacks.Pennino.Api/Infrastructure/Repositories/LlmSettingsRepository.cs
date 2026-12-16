// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Models;
using Klacks.Pennino.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Klacks.Pennino.Api.Infrastructure.Repositories;

/// <summary>
/// Stores the one model setting row (fixed id). A save replaces the row's values; the encrypted key is written as given.
/// </summary>
/// <param name="context">Database context of the current scope</param>
public sealed class LlmSettingsRepository(PenninoDbContext context) : ILlmSettingsRepository
{
    public Task<LlmSetting?> FindAsync(CancellationToken cancellationToken) =>
        context.LlmSettings.AsNoTracking().FirstOrDefaultAsync(setting => setting.Id == SingleRowIds.LlmSetting, cancellationToken);

    public async Task SaveAsync(LlmSetting setting, CancellationToken cancellationToken)
    {
        var stored = await context.LlmSettings.FirstOrDefaultAsync(row => row.Id == SingleRowIds.LlmSetting, cancellationToken);
        if (stored is null)
        {
            context.LlmSettings.Add(setting);
        }
        else
        {
            context.Entry(stored).CurrentValues.SetValues(setting);
        }

        await context.SaveChangesAsync(cancellationToken);
        context.ChangeTracker.Clear();
    }

    public Task DeleteAsync(CancellationToken cancellationToken) =>
        context.LlmSettings.Where(setting => setting.Id == SingleRowIds.LlmSetting).ExecuteDeleteAsync(cancellationToken);
}

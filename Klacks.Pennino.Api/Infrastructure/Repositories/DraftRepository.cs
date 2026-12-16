// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Orders;
using Klacks.Pennino.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Klacks.Pennino.Api.Infrastructure.Repositories;

/// <summary>
/// Reads drafts and their files and discards a draft with one conditional update, so a discard never overwrites a release or a
/// revision that came first.
/// </summary>
/// <param name="context">Database context of the current scope</param>
public sealed class DraftRepository(PenninoDbContext context) : IDraftRepository
{
    public Task<Draft?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        context.Drafts.AsNoTracking().FirstOrDefaultAsync(draft => draft.Id == id, cancellationToken);

    public Task<List<Draft>> ListByOrderAsync(Guid orderId, CancellationToken cancellationToken) =>
        context.Drafts.AsNoTracking().Where(draft => draft.OrderId == orderId).OrderBy(draft => draft.Round).ToListAsync(cancellationToken);

    public async Task<Dictionary<Guid, Draft>> LatestByOrderAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken cancellationToken)
    {
        var drafts = await context.Drafts.AsNoTracking()
            .Where(draft => orderIds.Contains(draft.OrderId))
            .Join(
                context.Orders.AsNoTracking(),
                draft => new { draft.OrderId, draft.Round },
                order => new { OrderId = order.Id, Round = order.CurrentRound },
                (draft, _) => draft)
            .ToListAsync(cancellationToken);
        return drafts.ToDictionary(draft => draft.OrderId);
    }

    public Task<DraftFile?> FindFileAsync(Guid draftId, DraftFileKind kind, CancellationToken cancellationToken) =>
        context.DraftFiles.AsNoTracking().FirstOrDefaultAsync(file => file.DraftId == draftId && file.Kind == kind, cancellationToken);

    public async Task<bool> TryDiscardAsync(Guid id, CancellationToken cancellationToken) =>
        await context.Drafts
            .Where(draft => draft.Id == id && draft.State == DraftState.AwaitingRelease)
            .ExecuteUpdateAsync(setters => setters.SetProperty(draft => draft.State, DraftState.Discarded), cancellationToken) == 1;
}

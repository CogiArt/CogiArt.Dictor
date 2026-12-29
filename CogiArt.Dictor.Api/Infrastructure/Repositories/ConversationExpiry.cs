// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Core;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Orders;
using CogiArt.Dictor.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CogiArt.Dictor.Api.Infrastructure.Repositories;

/// <summary>
/// Deletes the rows for good, one order per transaction that first locks the order row, as a new round does; the attached files are
/// deleted after the commit. Nothing of a conversation is logged.
/// </summary>
public sealed class ConversationExpiry(DictorDbContext context, IFileStore files, TimeProvider clock, IConversationRetention retention)
    : IConversationExpiry
{
    public async Task<bool> DeleteExpiredAsync(CancellationToken cancellationToken)
    {
        if (await FreshCutoffAsync(cancellationToken) is not { } cutoff)
        {
            return false;
        }

        var expired = await Expired(cutoff).Select(order => order.Id).ToListAsync(cancellationToken);
        foreach (var orderId in expired)
        {
            await DeleteIfExpiredAsync(orderId, cancellationToken);
        }

        return true;
    }

    public async Task<bool> DeleteIfExpiredAsync(Guid orderId, CancellationToken cancellationToken) =>
        await FreshCutoffAsync(cancellationToken) is { } cutoff
        && await DeleteWhenAmongAsync(Expired(cutoff), orderId, cancellationToken);

    public Task<bool> DeleteAsync(Guid orderId, CancellationToken cancellationToken) =>
        DeleteWhenAmongAsync(context.Orders, orderId, cancellationToken);

    private Task<DateTime?> FreshCutoffAsync(CancellationToken cancellationToken) =>
        retention.ExpiredAtOrBeforeFreshAsync(clock.GetUtcNow().UtcDateTime, cancellationToken);

    /// <summary>The orders whose conversation is too old and that wait for nothing of the owner.</summary>
    private IQueryable<Order> Expired(DateTime cutoff) =>
        context.Orders
            .Where(order => order.State != OrderState.AwaitingAnswer
                && context.OrderMessages.Any(message => message.OrderId == order.Id)
                && !context.OrderMessages.Any(message => message.OrderId == order.Id && message.CreatedUtc > cutoff)
                && !context.Drafts.Any(draft => draft.OrderId == order.Id && draft.State == DraftState.AwaitingRelease));

    private async Task<bool> DeleteWhenAmongAsync(IQueryable<Order> deletable, Guid orderId, CancellationToken cancellationToken)
    {
        List<string> keys;
        await using (var transaction = await context.Database.BeginTransactionAsync(cancellationToken))
        {
            var locked = await context.Orders.Where(order => order.Id == orderId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.CurrentRound, order => order.CurrentRound), cancellationToken);
            // Asked again under the lock: a round that came meanwhile keeps the conversation.
            if (locked == 0 || !await deletable.AnyAsync(order => order.Id == orderId, cancellationToken))
            {
                return false;
            }

            var attachments = context.OrderAttachments.Where(attachment => attachment.OrderId == orderId);
            keys = await attachments.Select(attachment => attachment.StorageKey).ToListAsync(cancellationToken);
            await attachments.ExecuteDeleteAsync(cancellationToken);
            await context.OrderMessages.Where(message => message.OrderId == orderId).ExecuteDeleteAsync(cancellationToken);
            if (!await context.Drafts.AnyAsync(draft => draft.OrderId == orderId, cancellationToken))
            {
                await context.Orders.Where(order => order.Id == orderId).ExecuteDeleteAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }

        keys.ForEach(files.Delete);
        return true;
    }
}

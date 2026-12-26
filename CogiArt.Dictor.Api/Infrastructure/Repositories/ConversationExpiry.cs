// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Core;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CogiArt.Dictor.Api.Infrastructure.Repositories;

/// <summary>
/// Deletes the rows for good, one order per transaction that first locks the order row, as a new round does; the attached files are
/// deleted after the commit. Nothing of a conversation is logged.
/// </summary>
public sealed class ConversationExpiry(DictorDbContext context, IFileStore files, TimeProvider clock) : IConversationExpiry
{
    public async Task DeleteExpiredAsync(CancellationToken cancellationToken)
    {
        var cutoff = KcConversationRetention.ExpiredAtOrBefore(clock.GetUtcNow().UtcDateTime);
        var expired = await context.Orders
            .Where(order => context.OrderMessages.Any(message => message.OrderId == order.Id)
                && !context.OrderMessages.Any(message => message.OrderId == order.Id && message.CreatedUtc > cutoff)
                && !context.Drafts.Any(draft => draft.OrderId == order.Id && draft.State == DraftState.AwaitingRelease))
            .Select(order => order.Id)
            .ToListAsync(cancellationToken);
        foreach (var orderId in expired)
        {
            await DeleteAsync(orderId, cancellationToken);
        }
    }

    public async Task<bool> DeleteAsync(Guid orderId, CancellationToken cancellationToken)
    {
        List<string> keys;
        await using (var transaction = await context.Database.BeginTransactionAsync(cancellationToken))
        {
            var locked = await context.Orders.Where(order => order.Id == orderId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.CurrentRound, order => order.CurrentRound), cancellationToken);
            if (locked == 0)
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

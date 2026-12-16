// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Orders;
using Klacks.Pennino.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Klacks.Pennino.Api.Infrastructure.Repositories;

/// <summary>
/// Stores orders and their rounds. A new round first updates the order row (round + 1 and the letter fields) under the condition that
/// it is open and still at the round that was read; that update locks the row until the commit, so a release, which locks the same
/// row first, and a second revision run one after the other. Then the draft awaiting release so far is superseded and the text and
/// the draft of the new round are inserted.
/// </summary>
/// <param name="context">Database context of the current scope</param>
public sealed class OrderRepository(PenninoDbContext context) : IOrderRepository
{
    public async Task AddAsync(Order order, OrderMessage message, BuiltDraft draft, CancellationToken cancellationToken)
    {
        draft.Draft.OrderId = order.Id;
        draft.Draft.Round = message.Round;
        context.Orders.Add(order);
        context.OrderMessages.Add(message);
        context.Drafts.Add(draft.Draft);
        context.DraftFiles.AddRange(draft.Files);
        await context.SaveChangesAsync(cancellationToken);
        context.ChangeTracker.Clear();
    }

    public async Task<RoundAddResult> TryAddRoundAsync(
        Order order, int expectedRound, OrderMessage message, BuiltDraft draft, CancellationToken cancellationToken)
    {
        var round = expectedRound + 1;
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var updated = await context.Orders
            .Where(stored => stored.Id == order.Id && stored.State == OrderState.Open && stored.CurrentRound == expectedRound)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(stored => stored.CurrentRound, round)
                    .SetProperty(stored => stored.Subject, order.Subject)
                    .SetProperty(stored => stored.Sender, order.Sender)
                    .SetProperty(stored => stored.Recipient, order.Recipient)
                    .SetProperty(stored => stored.Place, order.Place)
                    .SetProperty(stored => stored.Salutation, order.Salutation)
                    .SetProperty(stored => stored.Closing, order.Closing)
                    .SetProperty(stored => stored.Signature, order.Signature)
                    .SetProperty(stored => stored.UseModel, order.UseModel),
                cancellationToken);
        if (updated == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            var current = await context.Orders.AsNoTracking().FirstOrDefaultAsync(stored => stored.Id == order.Id, cancellationToken);
            return current is null ? RoundAddResult.UnknownOrder
                : current.State == OrderState.Released ? RoundAddResult.OrderReleased
                : RoundAddResult.RoundTaken;
        }

        await context.Drafts
            .Where(stored => stored.OrderId == order.Id && stored.State == DraftState.AwaitingRelease)
            .ExecuteUpdateAsync(setters => setters.SetProperty(stored => stored.State, DraftState.Superseded), cancellationToken);

        message.OrderId = order.Id;
        message.Round = round;
        draft.Draft.OrderId = order.Id;
        draft.Draft.Round = round;
        context.OrderMessages.Add(message);
        context.Drafts.Add(draft.Draft);
        context.DraftFiles.AddRange(draft.Files);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            context.ChangeTracker.Clear();
            await transaction.RollbackAsync(cancellationToken);
            return RoundAddResult.RoundTaken;
        }

        await transaction.CommitAsync(cancellationToken);
        context.ChangeTracker.Clear();
        return RoundAddResult.Added;
    }

    public Task<Order?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        context.Orders.AsNoTracking().FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    public Task<List<Order>> ListAsync(CancellationToken cancellationToken) =>
        context.Orders.AsNoTracking().OrderByDescending(order => order.CreatedUtc).ThenBy(order => order.Id).ToListAsync(cancellationToken);

    public Task<List<OrderMessage>> ListMessagesAsync(Guid orderId, CancellationToken cancellationToken) =>
        context.OrderMessages.AsNoTracking()
            .Where(message => message.OrderId == orderId)
            .OrderBy(message => message.Round)
            .ToListAsync(cancellationToken);
}

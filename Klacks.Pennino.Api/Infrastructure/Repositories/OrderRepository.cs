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
/// Stores orders and their rounds. A new round first updates the order row (round + 1, state and title) under the condition that it
/// is not released and still at the round that was read; that update locks the row until the commit, so a release, which locks the
/// same row first, and a second revision run one after the other. Then the latest draft as the round read it is checked with a no-op
/// conditional update, which locks its row: a fill of placeholders or a discard that came first makes the round RoundTaken, one that
/// comes later waits and then finds the draft superseded (a fill locks the order row first too, so both take the locks in the same
/// order). Then, when the round made a draft, the draft awaiting release so far is superseded; the messages, the attachments and the draft of the new round are inserted.
/// </summary>
/// <param name="context">Database context of the current scope</param>
public sealed class OrderRepository(PenninoDbContext context) : IOrderRepository
{
    private const int FirstRound = 1;

    public async Task AddAsync(
        Order order,
        IReadOnlyList<OrderMessage> messages,
        IReadOnlyList<OrderAttachment> attachments,
        BuiltDraft? draft,
        CancellationToken cancellationToken)
    {
        context.Orders.Add(order);
        Attach(order, order.CurrentRound, messages, attachments, draft);
        await context.SaveChangesAsync(cancellationToken);
        context.ChangeTracker.Clear();
    }

    public async Task<RoundAddResult> TryAddRoundAsync(
        Order order,
        int expectedRound,
        Draft? readLatest,
        IReadOnlyList<OrderMessage> messages,
        IReadOnlyList<OrderAttachment> attachments,
        BuiltDraft? draft,
        CancellationToken cancellationToken)
    {
        var round = expectedRound + 1;
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var updated = await context.Orders
            .Where(stored => stored.Id == order.Id && stored.State != OrderState.Released && stored.CurrentRound == expectedRound)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(stored => stored.CurrentRound, round)
                    .SetProperty(stored => stored.State, order.State)
                    .SetProperty(stored => stored.Subject, order.Subject),
                cancellationToken);
        if (updated == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            var current = await context.Orders.AsNoTracking().FirstOrDefaultAsync(stored => stored.Id == order.Id, cancellationToken);
            return current is null ? RoundAddResult.UnknownOrder
                : current.State == OrderState.Released ? RoundAddResult.OrderReleased
                : RoundAddResult.RoundTaken;
        }

        if (readLatest is not null && !await LockUnchangedAsync(readLatest, cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return RoundAddResult.RoundTaken;
        }

        if (draft is not null)
        {
            await context.Drafts
                .Where(stored => stored.OrderId == order.Id && stored.State == DraftState.AwaitingRelease)
                .ExecuteUpdateAsync(setters => setters.SetProperty(stored => stored.State, DraftState.Superseded), cancellationToken);
        }

        Attach(order, round, messages, attachments, draft);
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

    private async Task<bool> LockUnchangedAsync(Draft read, CancellationToken cancellationToken) =>
        await context.Drafts
            .Where(stored => stored.Id == read.Id
                && stored.State == read.State
                && stored.InsertedValues == read.InsertedValues
                && stored.Subject == read.Subject
                && stored.FieldsJson == read.FieldsJson
                && stored.Body == read.Body)
            .ExecuteUpdateAsync(setters => setters.SetProperty(stored => stored.InsertedValues, stored => stored.InsertedValues), cancellationToken) == 1;

    private void Attach(
        Order order, int round, IReadOnlyList<OrderMessage> messages, IReadOnlyList<OrderAttachment> attachments, BuiltDraft? draft)
    {
        foreach (var attachment in attachments)
        {
            attachment.OrderId = order.Id;
            attachment.Round = round;
            context.OrderAttachments.Add(attachment);
        }

        foreach (var message in messages)
        {
            message.OrderId = order.Id;
            message.Round = round;
            context.OrderMessages.Add(message);
        }

        if (draft is not null)
        {
            draft.Draft.OrderId = order.Id;
            draft.Draft.Round = round;
            context.Drafts.Add(draft.Draft);
            context.DraftFiles.AddRange(draft.Files);
        }
    }

    public Task<Order?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        context.Orders.AsNoTracking().FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    public Task<List<Order>> ListAsync(OrderListFilter filter, CancellationToken cancellationToken)
    {
        var query = context.Orders.AsNoTracking();
        if (filter.CreatedViaTokenId is { } tokenId)
        {
            query = query.Where(order => context.OrderMessages.Any(message => message.OrderId == order.Id
                && message.Round == FirstRound && message.Author == MessageAuthor.Owner && message.ViaTokenId == tokenId));
        }

        if (!filter.IncludeReleased)
        {
            query = query.Where(order => order.State != OrderState.Released);
        }

        query = query.OrderByDescending(order => order.CreatedUtc).ThenBy(order => order.Id);
        return (filter.Limit is { } limit ? query.Take(limit) : query).ToListAsync(cancellationToken);
    }

    public Task<List<OrderMessage>> ListMessagesAsync(Guid orderId, CancellationToken cancellationToken) =>
        context.OrderMessages.AsNoTracking()
            .Where(message => message.OrderId == orderId)
            .OrderBy(message => message.Round)
            .ThenBy(message => message.Author)
            .ToListAsync(cancellationToken);

    public Task<List<OrderMessage>> ListSummaryMessagesAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken cancellationToken) =>
        context.OrderMessages.AsNoTracking()
            .Where(message => orderIds.Contains(message.OrderId)
                && ((message.Round == FirstRound && message.Author == MessageAuthor.Owner) || message.Author == MessageAuthor.Pennino))
            .ToListAsync(cancellationToken);

    public Task<List<OrderAttachment>> ListAttachmentsAsync(Guid orderId, CancellationToken cancellationToken) =>
        context.OrderAttachments.AsNoTracking()
            .Where(attachment => attachment.OrderId == orderId)
            .OrderBy(attachment => attachment.Round)
            .ThenBy(attachment => attachment.Position)
            .ToListAsync(cancellationToken);
}

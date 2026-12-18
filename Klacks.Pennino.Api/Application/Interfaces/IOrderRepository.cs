// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Models.Orders;

namespace Klacks.Pennino.Api.Application.Interfaces;

/// <summary>
/// Self-committing access to orders, their texts and the rounds that add drafts.
/// </summary>
public interface IOrderRepository
{
    /// <summary>Stores a new order with the messages and attachments of round 1 and its first draft (null after a question) in one save.</summary>
    Task AddAsync(
        Order order,
        IReadOnlyList<OrderMessage> messages,
        IReadOnlyList<OrderAttachment> attachments,
        BuiltDraft? draft,
        CancellationToken cancellationToken);

    /// <summary>
    /// Adds the next round in one transaction that first locks the order row: only while the order is not released and its round is
    /// still <paramref name="expectedRound"/>, it writes state and title of <paramref name="order"/>, and stores the messages, the
    /// attachments and the draft as round <paramref name="expectedRound"/> + 1. With a draft, every draft awaiting release so far
    /// becomes superseded. When <paramref name="readLatest"/> is given, that draft must still have the state, subject, fields, body and
    /// insertedValues mark it was read with (checked under a row lock), else nothing is stored and the answer is
    /// <see cref="RoundAddResult.RoundTaken"/>.
    /// </summary>
    /// <param name="readLatest">The latest draft as it was read before the round ran; null when the order had none</param>
    Task<RoundAddResult> TryAddRoundAsync(
        Order order,
        int expectedRound,
        Draft? readLatest,
        IReadOnlyList<OrderMessage> messages,
        IReadOnlyList<OrderAttachment> attachments,
        BuiltDraft? draft,
        CancellationToken cancellationToken);

    Task<Order?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The orders the filter names, newest first; filter and limit run in the query.</summary>
    /// <param name="filter">Token, state and limit of the list</param>
    Task<List<Order>> ListAsync(OrderListFilter filter, CancellationToken cancellationToken);

    Task<List<OrderMessage>> ListMessagesAsync(Guid orderId, CancellationToken cancellationToken);

    /// <summary>
    /// The messages the order list needs: the owner's first text (round 1, for the origin marker) and every question of Pennino of
    /// the given orders.
    /// </summary>
    Task<List<OrderMessage>> ListSummaryMessagesAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken cancellationToken);

    /// <summary>The attachments of an order, by round and position.</summary>
    Task<List<OrderAttachment>> ListAttachmentsAsync(Guid orderId, CancellationToken cancellationToken);
}

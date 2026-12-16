// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Models.Orders;

namespace Klacks.Pennino.Api.Application.Interfaces;

/// <summary>
/// Self-committing access to orders, their texts and the rounds that add drafts.
/// </summary>
public interface IOrderRepository
{
    /// <summary>Stores a new order with its first text and first draft (round 1) in one save.</summary>
    Task AddAsync(Order order, OrderMessage message, BuiltDraft draft, CancellationToken cancellationToken);

    /// <summary>
    /// Adds the next round in one transaction that first locks the order row: only while the order is open and its round is still
    /// <paramref name="expectedRound"/>, it writes the letter fields of <paramref name="order"/>, marks every draft awaiting release
    /// as superseded and stores the text and the draft as round <paramref name="expectedRound"/> + 1.
    /// </summary>
    Task<RoundAddResult> TryAddRoundAsync(
        Order order, int expectedRound, OrderMessage message, BuiltDraft draft, CancellationToken cancellationToken);

    Task<Order?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<List<Order>> ListAsync(CancellationToken cancellationToken);

    Task<List<OrderMessage>> ListMessagesAsync(Guid orderId, CancellationToken cancellationToken);
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Interfaces;

/// <summary>
/// Removes the conversation of an order: its texts and the files attached to them. The order's title, its drafts and its filed
/// documents always stay; an order that has no draft at all is removed entirely.
/// </summary>
public interface IConversationExpiry
{
    /// <summary>
    /// Removes every conversation whose last message is too old, except of an order that waits for the owner: a draft that still awaits
    /// release, or a question of Dictor that is not answered.
    /// </summary>
    /// <returns>False when the retention is not known and nothing was looked at</returns>
    Task<bool> DeleteExpiredAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Removes the conversation of one order only when it is expired at the moment of the deletion, asked while the order is
    /// locked.
    /// </summary>
    /// <returns>False when nothing was removed</returns>
    Task<bool> DeleteIfExpiredAsync(Guid orderId, CancellationToken cancellationToken);

    /// <summary>Removes the conversation of one order at once, as the owner asks.</summary>
    /// <returns>False when there is no such order</returns>
    Task<bool> DeleteAsync(Guid orderId, CancellationToken cancellationToken);
}

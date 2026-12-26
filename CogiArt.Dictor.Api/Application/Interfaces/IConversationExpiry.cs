// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Interfaces;

/// <summary>
/// Removes the conversation of an order: its texts and the files attached to them. The order's title, its drafts and its filed
/// documents always stay; an order that has no draft at all is removed entirely.
/// </summary>
public interface IConversationExpiry
{
    /// <summary>
    /// Removes every conversation whose last message is too old, except of an order with a draft that still awaits release.
    /// </summary>
    Task DeleteExpiredAsync(CancellationToken cancellationToken);

    /// <summary>Removes the conversation of one order at once, as the owner asks.</summary>
    /// <returns>False when there is no such order</returns>
    Task<bool> DeleteAsync(Guid orderId, CancellationToken cancellationToken);
}

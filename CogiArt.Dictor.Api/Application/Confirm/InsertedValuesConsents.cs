// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Collections.Concurrent;

namespace CogiArt.Dictor.Api.Application.Confirm;

/// <summary>
/// The owner's consents, given in the confirmation, that the values typed in for placeholders go to the model with the next revision.
/// A consent holds once, for <see cref="ValidFor"/> and for exactly the draft content that was shown. Kept in memory only: after a
/// restart the owner is asked again.
/// </summary>
/// <param name="time">The moment a consent is given and used</param>
public sealed class InsertedValuesConsents(TimeProvider time)
{
    public static readonly TimeSpan ValidFor = TimeSpan.FromMinutes(5);

    private readonly ConcurrentDictionary<Guid, (string Version, DateTimeOffset Until)> _given = new();

    /// <param name="orderId">The order whose next revision may go to the model</param>
    /// <param name="version">The content that was shown (<see cref="DraftVersion"/>)</param>
    public void Give(Guid orderId, string version) => _given[orderId] = (version, time.GetUtcNow() + ValidFor);

    /// <summary>Uses the consent up, also when it does not fit.</summary>
    /// <param name="orderId">The order of the revision</param>
    /// <param name="version">The content the model would get</param>
    /// <returns>True when the owner agreed to exactly this content a short while ago</returns>
    public bool TryTake(Guid orderId, string version) =>
        _given.TryRemove(orderId, out var given)
        && given.Until > time.GetUtcNow()
        && string.Equals(given.Version, version, StringComparison.Ordinal);
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Models.Orders;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// What a composer gets for one round.
/// </summary>
/// <param name="Order">The order with its current letter fields</param>
/// <param name="MessageTexts">The owner's texts of all rounds, oldest first; the last one is the text of this round</param>
/// <param name="PreviousDraft">The draft of the previous round, null in round 1</param>
public sealed record CompositionRequest(Order Order, IReadOnlyList<string> MessageTexts, Draft? PreviousDraft)
{
    public string CurrentText => MessageTexts.Count == 0 ? string.Empty : MessageTexts[^1];
}

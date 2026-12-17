// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The answer of a new order and of every further owner text: the order's state and round, and either Pennino's question or the new
/// draft, and the files attached to the owner's message of this round (Truncated says that their text was cut at the limit).
/// </summary>
public sealed record OrderTurnResponse(
    Guid OrderId, OrderState State, int Round, string? Question, DraftResponse? Draft, IReadOnlyList<AttachmentResponse> Attachments);

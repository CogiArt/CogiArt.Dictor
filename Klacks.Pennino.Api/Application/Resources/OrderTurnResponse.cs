// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The answer of a new order and of every further owner text: the order's state and round, and either Pennino's question or the new
/// draft.
/// </summary>
public sealed record OrderTurnResponse(Guid OrderId, OrderState State, int Round, string? Question, DraftResponse? Draft);

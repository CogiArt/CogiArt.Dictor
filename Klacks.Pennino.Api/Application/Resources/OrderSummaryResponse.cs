// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// An order in <c>GET api/orders</c>, newest first, with its latest draft.
/// </summary>
public sealed record OrderSummaryResponse(
    Guid Id,
    DateTime CreatedUtc,
    string Subject,
    string TemplateKey,
    bool UseModel,
    OrderState State,
    int CurrentRound,
    DraftSummaryResponse? LatestDraft);

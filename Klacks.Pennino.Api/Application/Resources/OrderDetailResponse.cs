// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The answer of <c>GET api/orders/{id}</c>: the order, its conversation and its drafts, oldest first.
/// </summary>
public sealed record OrderDetailResponse(
    Guid Id,
    DateTime CreatedUtc,
    string Subject,
    string TemplateKey,
    bool Verbatim,
    OrderState State,
    int CurrentRound,
    IReadOnlyList<OrderMessageResponse> Messages,
    IReadOnlyList<DraftSummaryResponse> Drafts);

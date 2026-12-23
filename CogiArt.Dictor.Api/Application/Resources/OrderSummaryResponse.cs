// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// An order in <c>GET api/orders</c>, newest first, with its latest draft, the origin marker of its first owner text (null when the
/// owner wrote it) Dictor's open question (only while the order awaits an answer) and a short plain-text excerpt of the latest draft.
/// </summary>
public sealed record OrderSummaryResponse(
    Guid Id,
    DateTime CreatedUtc,
    string Subject,
    bool Verbatim,
    OrderState State,
    int CurrentRound,
    DraftSummaryResponse? LatestDraft,
    ToolOriginResponse? ViaTool,
    string? PendingQuestion,
    string? Excerpt);

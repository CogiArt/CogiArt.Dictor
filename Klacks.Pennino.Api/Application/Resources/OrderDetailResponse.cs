// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The answer of <c>GET api/orders/{id}</c>: the order, its texts and its drafts, oldest round first.
/// </summary>
public sealed record OrderDetailResponse(
    Guid Id,
    DateTime CreatedUtc,
    string TemplateKey,
    string Subject,
    string Sender,
    string Recipient,
    string Place,
    string Salutation,
    string Closing,
    string Signature,
    bool UseModel,
    OrderState State,
    int CurrentRound,
    IReadOnlyList<OrderMessageResponse> Messages,
    IReadOnlyList<DraftSummaryResponse> Drafts);

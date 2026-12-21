// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// A draft in an order list or order detail; insertedValues is true when the owner typed real values for its placeholders in Dictor.
/// </summary>
public sealed record DraftSummaryResponse(
    Guid Id, int Round, DraftState State, DateTime CreatedUtc, string TemplateKey, DraftFormat Format, bool PreviewAvailable, bool InsertedValues);

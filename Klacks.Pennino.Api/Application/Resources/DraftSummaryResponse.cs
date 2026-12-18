// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// A draft in an order list or order detail; insertedValues is true when the owner typed real values for its placeholders in Pennino.
/// </summary>
public sealed record DraftSummaryResponse(
    Guid Id, int Round, DraftState State, DateTime CreatedUtc, string TemplateKey, DraftFormat Format, bool PreviewAvailable, bool InsertedValues);

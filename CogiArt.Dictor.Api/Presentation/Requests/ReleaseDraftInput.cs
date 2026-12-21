// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using CogiArt.Dictor.Api.Presentation.Constants;

namespace CogiArt.Dictor.Api.Presentation.Requests;

public sealed class ReleaseDraftInput
{
    [StringLength(OrderRequestLimits.MaxHashInputLength)]
    public string? Sha256 { get; init; }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using CogiArt.Dictor.Api.Presentation.Constants;

namespace CogiArt.Dictor.Api.Presentation.Requests;

/// <summary>
/// The body of <c>POST api/drafts/{id}/placeholders</c>: the SHA-256 shown with the draft and the typed value per placeholder.
/// </summary>
public sealed class FillPlaceholdersInput
{
    [StringLength(OrderRequestLimits.MaxHashInputLength)]
    public string? Sha256 { get; init; }

    public Dictionary<string, string>? Values { get; init; }

    public override string ToString() => nameof(FillPlaceholdersInput);
}

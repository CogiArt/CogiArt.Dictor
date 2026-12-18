// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Presentation.Requests;

public sealed class ProfileInput
{
    [StringLength(ProfileLimits.SenderMaxLength)]
    public string? Sender { get; init; }

    [StringLength(ProfileLimits.PlaceMaxLength)]
    public string? Place { get; init; }

    [StringLength(ProfileLimits.CountryLength)]
    public string? Country { get; init; }

    [StringLength(ProfileLimits.SignatureMaxLength)]
    public string? Signature { get; init; }

    [StringLength(ProfileLimits.LanguageMaxLength)]
    public string? Language { get; init; }

    public override string ToString() => nameof(ProfileInput);
}

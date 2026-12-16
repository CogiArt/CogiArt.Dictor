// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Application.Constants;

namespace Klacks.Pennino.Api.Presentation.Requests;

public sealed class OwnerSetupInput
{
    [Required(AllowEmptyStrings = false)]
    [StringLength(OwnerPasswordRules.MaxLength, MinimumLength = OwnerPasswordRules.MinLength)]
    public string Password { get; init; } = string.Empty;

    public override string ToString() => nameof(OwnerSetupInput);
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Presentation.Requests;

public sealed class ReviseOrderInput
{
    [StringLength(OrderLimits.OwnerTextMaxLength)]
    public string? Text { get; init; }

    public bool ConfirmInsertedValues { get; init; }

    public override string ToString() => nameof(ReviseOrderInput);
}

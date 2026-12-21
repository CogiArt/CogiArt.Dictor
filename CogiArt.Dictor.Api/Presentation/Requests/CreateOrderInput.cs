// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using CogiArt.Dictor.Api.Domain.Constants;

namespace CogiArt.Dictor.Api.Presentation.Requests;

public sealed class CreateOrderInput
{
    [StringLength(OrderLimits.OwnerTextMaxLength)]
    public string? Text { get; init; }

    public bool Verbatim { get; init; }

    [StringLength(OrderLimits.TemplateKeyMaxLength)]
    public string? TemplateKey { get; init; }

    public override string ToString() => nameof(CreateOrderInput);
}

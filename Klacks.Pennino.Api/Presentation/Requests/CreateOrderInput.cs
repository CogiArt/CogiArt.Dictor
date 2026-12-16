// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Presentation.Requests;

public sealed class CreateOrderInput
{
    [StringLength(OrderLimits.TemplateKeyMaxLength)]
    public string? TemplateKey { get; init; }

    [StringLength(OrderLimits.FieldMaxLength)]
    public string? Subject { get; init; }

    [StringLength(OrderLimits.FieldMaxLength)]
    public string? Sender { get; init; }

    [StringLength(OrderLimits.FieldMaxLength)]
    public string? Recipient { get; init; }

    [StringLength(OrderLimits.FieldMaxLength)]
    public string? Place { get; init; }

    [StringLength(OrderLimits.FieldMaxLength)]
    public string? Salutation { get; init; }

    [StringLength(OrderLimits.FieldMaxLength)]
    public string? Closing { get; init; }

    [StringLength(OrderLimits.FieldMaxLength)]
    public string? Signature { get; init; }

    public bool UseModel { get; init; }

    [StringLength(OrderLimits.OwnerTextMaxLength)]
    public string? Text { get; init; }

    public override string ToString() => nameof(CreateOrderInput);
}

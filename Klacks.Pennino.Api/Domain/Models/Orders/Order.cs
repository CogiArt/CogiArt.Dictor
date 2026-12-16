// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Domain.Models.Orders;

/// <summary>
/// One writing order of the owner: the template, the letter fields typed in the form, whether the model writes the text, and the
/// current round (the number of the last message and draft). A released order is finished and takes no further round.
/// </summary>
public class Order
{
    public Guid Id { get; set; }

    public DateTime CreatedUtc { get; set; }

    [MaxLength(OrderLimits.TemplateKeyMaxLength)]
    public string TemplateKey { get; set; } = string.Empty;

    [MaxLength(OrderLimits.FieldMaxLength)]
    public string Subject { get; set; } = string.Empty;

    [MaxLength(OrderLimits.FieldMaxLength)]
    public string Sender { get; set; } = string.Empty;

    [MaxLength(OrderLimits.FieldMaxLength)]
    public string Recipient { get; set; } = string.Empty;

    [MaxLength(OrderLimits.FieldMaxLength)]
    public string Place { get; set; } = string.Empty;

    [MaxLength(OrderLimits.FieldMaxLength)]
    public string Salutation { get; set; } = string.Empty;

    [MaxLength(OrderLimits.FieldMaxLength)]
    public string Closing { get; set; } = string.Empty;

    [MaxLength(OrderLimits.FieldMaxLength)]
    public string Signature { get; set; } = string.Empty;

    public bool UseModel { get; set; }

    public OrderState State { get; set; }

    public int CurrentRound { get; set; }
}

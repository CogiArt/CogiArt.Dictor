// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Domain.Models.Orders;

/// <summary>
/// One free writing order of the owner. <see cref="Verbatim"/> orders take the owner's text as it is into the template
/// <see cref="TemplateKey"/>; the other orders go to the model, which picks the template itself (a template key set here is only the
/// owner's preference). <see cref="Subject"/> is the title shown in lists: the start of the order text, then the subject of the latest
/// draft. Every owner text starts a round; a round ends with a question of Pennino (state <see cref="OrderState.AwaitingAnswer"/>) or
/// a draft. A released order is finished and takes no further round.
/// </summary>
public class Order
{
    public Guid Id { get; set; }

    public DateTime CreatedUtc { get; set; }

    [MaxLength(OrderLimits.TemplateKeyMaxLength)]
    public string TemplateKey { get; set; } = string.Empty;

    [MaxLength(OrderLimits.FieldMaxLength)]
    public string Subject { get; set; } = string.Empty;

    public bool Verbatim { get; set; }

    public OrderState State { get; set; }

    public int CurrentRound { get; set; }
}

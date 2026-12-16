// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Domain.Models.Orders;

/// <summary>
/// The letter made in one round of an order: the composed texts it was rendered from, who composed them, whether a page preview
/// exists, and its state. Only a draft awaiting release can be released or discarded.
/// </summary>
public class Draft
{
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }

    public int Round { get; set; }

    public DraftState State { get; set; }

    public DateTime CreatedUtc { get; set; }

    public ComposerKind ComposedBy { get; set; }

    public ComposeWarning ComposeWarning { get; set; }

    [MaxLength(OrderLimits.FieldMaxLength)]
    public string Subject { get; set; } = string.Empty;

    [MaxLength(OrderLimits.FieldMaxLength)]
    public string Salutation { get; set; } = string.Empty;

    [MaxLength(OrderLimits.FieldMaxLength)]
    public string Closing { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public bool PreviewAvailable { get; set; }
}

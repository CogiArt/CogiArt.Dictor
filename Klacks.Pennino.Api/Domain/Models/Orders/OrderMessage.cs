// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Domain.Models.Orders;

/// <summary>
/// The owner's text of one round of an order, stored verbatim: round 1 is the order itself, every later round a revision.
/// </summary>
public class OrderMessage
{
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }

    public int Round { get; set; }

    [MaxLength(OrderLimits.OwnerTextMaxLength)]
    public string Text { get; set; } = string.Empty;

    public DateTime CreatedUtc { get; set; }
}

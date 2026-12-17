// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Domain.Models.Orders;

/// <summary>
/// One message of an order's conversation, stored verbatim: the owner's text that starts a round (round 1 is the order itself), or
/// the question Pennino asked in that round. One message per round and author.
/// </summary>
public class OrderMessage
{
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }

    public int Round { get; set; }

    public MessageAuthor Author { get; set; }

    [MaxLength(OrderLimits.OwnerTextMaxLength)]
    public string Text { get; set; } = string.Empty;

    public DateTime CreatedUtc { get; set; }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Domain.Models.Orders;

/// <summary>
/// One message of an order's conversation, stored verbatim: the owner's text that starts a round (round 1 is the order itself), or
/// the question Pennino asked in that round. One message per round and author. An owner message written by an external AI tool over
/// MCP carries the origin marker: the id of the token (no foreign key, so the rows stay readable after the token is gone) and the
/// token's label and last four characters as they were at the time of writing.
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

    public Guid? ViaTokenId { get; set; }

    [MaxLength(FieldLimits.McpLabelLength)]
    public string? ViaTokenLabel { get; set; }

    [MaxLength(FieldLimits.McpDisplaySuffixLength)]
    public string? ViaTokenSuffix { get; set; }
}

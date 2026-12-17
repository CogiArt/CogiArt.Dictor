// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Domain.Models.Orders;

/// <summary>
/// A file the owner attached to the message of one round of an order. The bytes lie in the file store under a key the store made
/// (<see cref="StorageKey"/>); <see cref="FileName"/> is only shown, never used as a path. <see cref="Text"/> is the extracted text
/// (cut at the limit of the message, then <see cref="Truncated"/>); it goes to the model as data in every later round.
/// </summary>
public class OrderAttachment
{
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }

    public int Round { get; set; }

    public int Position { get; set; }

    [MaxLength(AttachmentLimits.FileNameMaxLength)]
    public string FileName { get; set; } = string.Empty;

    public AttachmentKind Kind { get; set; }

    public long SizeBytes { get; set; }

    [MaxLength(OrderLimits.StorageKeyMaxLength)]
    public string StorageKey { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    public bool Truncated { get; set; }

    public DateTime CreatedUtc { get; set; }
}

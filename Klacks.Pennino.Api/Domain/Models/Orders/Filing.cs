// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Domain.Models.Orders;

/// <summary>
/// A released letter: a copy of exactly the Word bytes the owner released (same SHA-256), with the file name of the download.
/// </summary>
public class Filing
{
    public Guid Id { get; set; }

    public Guid DraftId { get; set; }

    [MaxLength(OrderLimits.Sha256HexLength)]
    public string Sha256 { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    [MaxLength(OrderLimits.FileNameMaxLength)]
    public string FileName { get; set; } = string.Empty;

    public DateTime FiledUtc { get; set; }

    [MaxLength(OrderLimits.StorageKeyMaxLength)]
    public string StorageKey { get; set; } = string.Empty;
}

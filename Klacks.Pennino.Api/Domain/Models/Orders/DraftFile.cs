// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Domain.Models.Orders;

/// <summary>
/// A file of a draft on disk: the Word document or its PDF preview, with the lower-case hex SHA-256 and the size of its bytes.
/// </summary>
public class DraftFile
{
    public Guid Id { get; set; }

    public Guid DraftId { get; set; }

    public DraftFileKind Kind { get; set; }

    [MaxLength(OrderLimits.Sha256HexLength)]
    public string Sha256 { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    [MaxLength(OrderLimits.StorageKeyMaxLength)]
    public string StorageKey { get; set; } = string.Empty;
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Models.Orders;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// An attachment that was checked and read but is not stored yet: the row to store and the bytes for the file store.
/// </summary>
public sealed record PendingAttachment(OrderAttachment Attachment, byte[] Bytes)
{
    public override string ToString() => nameof(PendingAttachment);
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The result of reading one attachment: its kind and text, or the error code that refuses it.
/// </summary>
/// <param name="Kind">The kind found by the content; null when refused</param>
/// <param name="Text">The extracted text, empty when refused</param>
/// <param name="Truncated">True when the text was cut (character budget or PDF page limit)</param>
/// <param name="ErrorCode">One of the attachment error codes, null when the file was read</param>
public sealed record AttachmentReadResult(AttachmentKind? Kind, string Text, bool Truncated, string? ErrorCode)
{
    public static AttachmentReadResult Refused(string errorCode) => new(null, string.Empty, false, errorCode);

    public override string ToString() => $"{nameof(AttachmentReadResult)} {Kind} {ErrorCode}";
}

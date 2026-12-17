// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// One uploaded file, held in memory until the round is through: the name the browser sent (only shown) and the bytes.
/// </summary>
/// <param name="FileName">The file name of the upload, untrusted</param>
/// <param name="Bytes">The content</param>
public sealed record AttachmentUpload(string FileName, byte[] Bytes)
{
    public override string ToString() => nameof(AttachmentUpload);
}

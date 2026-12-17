// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The bytes of a released document, the file name of its download and whether it is a Word or a Markdown file.
/// </summary>
public sealed record FileDownload(byte[] Bytes, string FileName, DraftFormat Format)
{
    public override string ToString() => $"{nameof(FileDownload)} {FileName}";
}

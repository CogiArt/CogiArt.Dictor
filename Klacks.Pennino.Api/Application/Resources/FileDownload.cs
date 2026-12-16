// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The bytes of a released letter and the file name of its download.
/// </summary>
public sealed record FileDownload(byte[] Bytes, string FileName)
{
    public override string ToString() => $"{nameof(FileDownload)} {FileName}";
}

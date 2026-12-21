// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Interfaces;

public interface IPreviewConverter
{
    Task<byte[]> ConvertToPdfAsync(byte[] document, string extension, CancellationToken cancellationToken);
}

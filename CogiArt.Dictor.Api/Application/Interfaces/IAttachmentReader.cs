// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;

namespace CogiArt.Dictor.Api.Application.Interfaces;

/// <summary>
/// Decides the kind of an uploaded file by its content and extracts its text, bounded in time and size.
/// </summary>
public interface IAttachmentReader
{
    /// <param name="upload">The uploaded file</param>
    /// <param name="maxChars">The most characters of text wanted; more is cut and marked truncated</param>
    Task<AttachmentReadResult> ReadAsync(AttachmentUpload upload, int maxChars, CancellationToken cancellationToken);
}

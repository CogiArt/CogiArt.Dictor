// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Constants;

namespace CogiArt.Dictor.Api.Presentation.Constants;

/// <summary>
/// Size limit of an order or revision sent as <c>multipart/form-data</c> with attachments: five files of at most 10 MB plus 1 MB for
/// the text and the multipart framing. A bigger body is refused with 413 while it is read. The form field name of the files.
/// </summary>
public static class AttachmentRequestLimits
{
    private const int FramingBytes = 1024 * 1024;

    public const long MaxBodyBytes = ((long)AttachmentLimits.MaxFilesPerMessage * AttachmentLimits.MaxFileBytes) + FramingBytes;
    public const string FilesFieldName = "files";
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Domain.Enums;

/// <summary>
/// The kind of an attachment, decided by its content (and the extension for the two text kinds).
/// </summary>
public enum AttachmentKind
{
    Pdf,
    Docx,
    Text,
    Markdown,
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Tests.Attachments;

/// <summary>
/// A reader that takes every file as a PDF with the given text, for texts a real extractor may yield but no fixture can make.
/// </summary>
/// <param name="text">The text of every file</param>
internal sealed class StubAttachmentReader(string text) : IAttachmentReader
{
    public Task<AttachmentReadResult> ReadAsync(AttachmentUpload upload, int maxChars, CancellationToken cancellationToken) =>
        Task.FromResult(new AttachmentReadResult(AttachmentKind.Pdf, text, false, null));
}

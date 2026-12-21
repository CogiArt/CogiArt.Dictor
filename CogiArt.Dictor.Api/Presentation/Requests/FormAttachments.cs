// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Constants;

namespace CogiArt.Dictor.Api.Presentation.Requests;

/// <summary>
/// Copies the uploaded files of a form into memory, after the count and the size of every file were checked (so a file over the limit
/// is never read): tooManyAttachments, or attachmentTooLarge with the shown name of the file as reason.
/// </summary>
public static class FormAttachments
{
    /// <param name="files">The files of the form, null when none were sent</param>
    public static async Task<Outcome<IReadOnlyList<AttachmentUpload>>> ReadAsync(
        IReadOnlyList<IFormFile>? files, CancellationToken cancellationToken)
    {
        if (files is null || files.Count == 0)
        {
            return Outcome<IReadOnlyList<AttachmentUpload>>.Ok([]);
        }

        if (files.Count > AttachmentLimits.MaxFilesPerMessage)
        {
            return Outcome<IReadOnlyList<AttachmentUpload>>.Fail(ErrorCodes.TooManyAttachments);
        }

        var oversized = files.FirstOrDefault(file => file.Length > AttachmentLimits.MaxFileBytes);
        if (oversized is not null)
        {
            return Outcome<IReadOnlyList<AttachmentUpload>>.Fail(ErrorCodes.AttachmentTooLarge, AttachmentNames.Shown(oversized.FileName));
        }

        var uploads = new List<AttachmentUpload>(files.Count);
        foreach (var file in files)
        {
            using var buffer = new MemoryStream((int)file.Length);
            await file.CopyToAsync(buffer, cancellationToken);
            uploads.Add(new AttachmentUpload(file.FileName, buffer.ToArray()));
        }

        return Outcome<IReadOnlyList<AttachmentUpload>>.Ok(uploads);
    }
}

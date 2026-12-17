// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Orders;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Takes the attachments of one owner message: checks count and size, reads every file in memory (kind by content, text bounded),
/// shares the character budget of the message among the files in their order (later text is cut and marked), removes control
/// characters from the text whatever reader made it (the database refuses NUL), and only after the
/// round went through writes the bytes to the file store under keys the store makes. Files of a round that was not stored are deleted
/// again. Names and texts of attachments are never logged.
/// </summary>
/// <param name="reader">Decides the kind and extracts the text</param>
/// <param name="files">Keeps the bytes</param>
/// <param name="time">The creation time of the rows</param>
public sealed class AttachmentIntake(IAttachmentReader reader, IFileStore files, TimeProvider time)
{
    /// <param name="uploads">The files of the message, in the order the owner added them</param>
    /// <returns>The read attachments (not stored yet), or the error code with the shown name of the refused file as reason</returns>
    public async Task<Outcome<IReadOnlyList<PendingAttachment>>> ReadAsync(
        IReadOnlyList<AttachmentUpload> uploads, CancellationToken cancellationToken)
    {
        if (uploads.Count > AttachmentLimits.MaxFilesPerMessage)
        {
            return Outcome<IReadOnlyList<PendingAttachment>>.Fail(ErrorCodes.TooManyAttachments);
        }

        var nowUtc = time.GetUtcNow().UtcDateTime;
        var budget = AttachmentLimits.MaxTextCharsPerMessage;
        var pending = new List<PendingAttachment>(uploads.Count);
        foreach (var upload in uploads)
        {
            var name = AttachmentNames.Shown(upload.FileName);
            if (upload.Bytes.Length > AttachmentLimits.MaxFileBytes)
            {
                return Outcome<IReadOnlyList<PendingAttachment>>.Fail(ErrorCodes.AttachmentTooLarge, name);
            }

            var read = await reader.ReadAsync(upload, Math.Max(budget, 0), cancellationToken);
            if (read.ErrorCode is { } error)
            {
                return Outcome<IReadOnlyList<PendingAttachment>>.Fail(error, name);
            }

            var text = SafeText.WithoutControlCharacters(read.Text);
            budget -= text.Length;
            pending.Add(new PendingAttachment(
                new OrderAttachment
                {
                    Id = Guid.NewGuid(),
                    Position = pending.Count,
                    FileName = name,
                    Kind = read.Kind!.Value,
                    SizeBytes = upload.Bytes.Length,
                    Text = text,
                    Truncated = read.Truncated,
                    CreatedUtc = nowUtc,
                },
                upload.Bytes));
        }

        return Outcome<IReadOnlyList<PendingAttachment>>.Ok(pending);
    }

    /// <summary>Writes the bytes of every attachment and sets its storage key; on a failure the files written so far are deleted.</summary>
    public async Task StoreAsync(IReadOnlyList<PendingAttachment> pending, CancellationToken cancellationToken)
    {
        try
        {
            foreach (var item in pending)
            {
                item.Attachment.StorageKey = await files.SaveAsync(item.Bytes, ExtensionOf(item.Attachment.Kind), cancellationToken);
            }
        }
        catch
        {
            Delete(pending);
            throw;
        }
    }

    /// <summary>Deletes the stored files of attachments whose round was not stored.</summary>
    public void Delete(IReadOnlyList<PendingAttachment> pending)
    {
        foreach (var item in pending.Where(item => item.Attachment.StorageKey.Length > 0))
        {
            files.Delete(item.Attachment.StorageKey);
        }
    }

    private static string ExtensionOf(AttachmentKind kind) => kind switch
    {
        AttachmentKind.Pdf => FileExtensions.Pdf,
        AttachmentKind.Docx => FileExtensions.Docx,
        AttachmentKind.Markdown => FileExtensions.Markdown,
        _ => FileExtensions.Text,
    };
}

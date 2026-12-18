// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Deletes from disk the files (Word, Excel, PowerPoint, PDF preview, Markdown) of the discarded and superseded drafts of one order, after the state change
/// was stored. Bytes a filing or a live draft still names are never touched; filings keep their own copy anyway. The rows of the
/// draft files (hash, size) stay, and so do the draft's body and fields in the database and the attachments of the order (a later
/// revision still needs their text). Deleting is idempotent: a file already gone is skipped.
/// </summary>
/// <param name="drafts">Lists the keys that may go</param>
/// <param name="files">Deletes the bytes</param>
public sealed class DroppedDraftFiles(IDraftRepository drafts, IFileStore files)
{
    /// <param name="orderId">The order whose dropped drafts lose their files</param>
    public async Task DeleteAsync(Guid orderId, CancellationToken cancellationToken)
    {
        foreach (var key in await drafts.ListDroppedFileKeysAsync(orderId, cancellationToken))
        {
            files.Delete(key);
        }
    }
}

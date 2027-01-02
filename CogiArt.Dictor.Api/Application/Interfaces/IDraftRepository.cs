// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Orders;

namespace CogiArt.Dictor.Api.Application.Interfaces;

/// <summary>
/// Self-committing access to drafts and their files. A draft is released only through the filing writer.
/// </summary>
public interface IDraftRepository
{
    Task<Draft?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<List<Draft>> ListByOrderAsync(Guid orderId, CancellationToken cancellationToken);

    /// <summary>The latest draft (highest round) of every given order that has one.</summary>
    Task<Dictionary<Guid, Draft>> LatestByOrderAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken cancellationToken);

    /// <summary>The recipients of all drafts that have one, oldest draft first; for an e-mail, which has no field for it, whom its salutation addresses.</summary>
    Task<IReadOnlyList<string>> ListRecipientsAsync(CancellationToken cancellationToken);

    Task<DraftFile?> FindFileAsync(Guid draftId, DraftFileKind kind, CancellationToken cancellationToken);

    /// <summary>Marks the draft discarded, but only while it awaits release.</summary>
    /// <returns>False when the draft does not exist or does not await release</returns>
    Task<bool> TryDiscardAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Replaces subject, fields, body, preview flag and files of a draft in one transaction, but only while it awaits release and
    /// still has the fields and body that were read; the order takes the new subject when it showed the old one.
    /// </summary>
    /// <param name="read">The draft as it was read</param>
    /// <param name="rebuilt">The same draft made again, with its new files on disk</param>
    /// <returns>The storage keys of the replaced files; null when the draft changed meanwhile or no longer awaits release</returns>
    Task<List<string>?> TryReplaceContentAsync(Draft read, BuiltDraft rebuilt, CancellationToken cancellationToken);

    /// <summary>
    /// The storage keys of the files of the discarded and superseded drafts of one order, without every key that a filing or a file of
    /// a draft awaiting release or released still names.
    /// </summary>
    Task<List<string>> ListDroppedFileKeysAsync(Guid orderId, CancellationToken cancellationToken);
}

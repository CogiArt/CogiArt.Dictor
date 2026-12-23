// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Releases a draft bound to the hash the owner saw: the draft must await release (else notReleasable) and the given SHA-256 must
/// equal the stored one (else hashMismatch). The stored bytes of its primary file (Word or Markdown) are read back and checked against their stored hash, then the
/// filer keeps a copy of exactly them; nothing is rendered again. Only the release command handler uses this service.
/// </summary>
/// <param name="drafts">Reads the draft and its Word file</param>
/// <param name="files">Reads the stored bytes</param>
/// <param name="filer">Stores the filing and marks draft and order released</param>
/// <param name="time">The release time and the date in the file name</param>
public sealed class DraftReleaseService(IDraftRepository drafts, IFileStore files, IFilingWriter filer, TimeProvider time)
    : IDraftReleaseService
{
    public async Task<Outcome<FilingResponse>> ReleaseAsync(Guid draftId, string sha256, CancellationToken cancellationToken)
    {
        var draft = await drafts.FindAsync(draftId, cancellationToken);
        if (draft is null)
        {
            return Outcome<FilingResponse>.Fail(ErrorCodes.NotFound);
        }

        if (draft.State != DraftState.AwaitingRelease)
        {
            return Outcome<FilingResponse>.Fail(ErrorCodes.NotReleasable);
        }

        var document = await drafts.FindFileAsync(draftId, DraftFiles.PrimaryKind(draft.Format), cancellationToken)
            ?? throw new InvalidOperationException("A draft awaiting release has no primary file.");
        if (!Sha256Hex.Matches(document.Sha256, sha256))
        {
            return Outcome<FilingResponse>.Fail(ErrorCodes.HashMismatch);
        }

        var bytes = await files.ReadAsync(document.StorageKey, cancellationToken);
        if (Sha256Hex.Of(bytes) != document.Sha256)
        {
            throw new InvalidOperationException("The stored file of a draft no longer has its stored SHA-256.");
        }

        var filedUtc = time.GetUtcNow().UtcDateTime;
        var fileName = FilingFileName.Build(
            draft.Subject,
            DateOnly.FromDateTime(time.GetLocalNow().DateTime),
            DraftFiles.ExtensionOf(document.Kind),
            TemplateCatalog.Find(draft.TemplateKey)?.FallbackFileName ?? FilingFileName.FallbackName);
        var filingId = await filer.FileAsync(draft, document, bytes, fileName, filedUtc, cancellationToken);
        if (filingId is null)
        {
            return Outcome<FilingResponse>.Fail(ErrorCodes.NotReleasable);
        }

        return Outcome<FilingResponse>.Ok(new FilingResponse(
            filingId.Value, draft.Id, draft.OrderId, draft.Subject, fileName, document.Sha256, document.SizeBytes, filedUtc,
            draft.TemplateKey, draft.Format, DraftExcerpt.From(draft.Body)));
    }
}

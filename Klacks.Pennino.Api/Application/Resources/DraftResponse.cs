// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The answer of <c>GET api/drafts/{id}</c> and the draft of a new round: template, format, fields, body, the SHA-256 of the file
/// the owner can release (Word or Markdown), whether a preview exists and the Distill placeholders still open in it (distinct, in the
/// order of their first appearance; the values typed in for others are only in the draft text) and whether it holds such typed-in
/// values (insertedValues; a revision then hands them to the model). The file itself is never downloadable before the release.
/// </summary>
public sealed record DraftResponse(
    Guid Id,
    Guid OrderId,
    int Round,
    DraftState State,
    DateTime CreatedUtc,
    ComposerKind ComposedBy,
    string TemplateKey,
    DraftFormat Format,
    string Subject,
    DraftFields Fields,
    string Body,
    string Sha256,
    long SizeBytes,
    bool PreviewAvailable,
    Guid? FilingId,
    IReadOnlyList<string> Placeholders,
    bool InsertedValues);

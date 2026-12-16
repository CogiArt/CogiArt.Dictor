// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The answer of <c>GET api/drafts/{id}</c> and of a new order or revision: the composed texts, the SHA-256 of the Word bytes the
/// owner can release, and whether a preview exists. The Word bytes themselves are never downloadable before the release.
/// </summary>
public sealed record DraftResponse(
    Guid Id,
    Guid OrderId,
    int Round,
    DraftState State,
    DateTime CreatedUtc,
    ComposerKind ComposedBy,
    ComposeWarning ComposeWarning,
    string Subject,
    string Salutation,
    string Closing,
    string Body,
    string Sha256,
    long SizeBytes,
    bool PreviewAvailable,
    Guid? FilingId);

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// A released letter in <c>GET api/filings</c> and the answer of a release.
/// </summary>
public sealed record FilingResponse(
    Guid Id,
    Guid DraftId,
    Guid OrderId,
    string Subject,
    string FileName,
    string Sha256,
    long SizeBytes,
    DateTime FiledUtc);

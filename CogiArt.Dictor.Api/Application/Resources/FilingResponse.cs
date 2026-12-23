// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// A released letter in <c>GET api/filings</c> and the answer of a release, with template, format and a short plain-text
/// excerpt of the released draft.
/// </summary>
public sealed record FilingResponse(
    Guid Id,
    Guid DraftId,
    Guid OrderId,
    string Subject,
    string FileName,
    string Sha256,
    long SizeBytes,
    DateTime FiledUtc,
    string TemplateKey,
    DraftFormat Format,
    string? Excerpt);

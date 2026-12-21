// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// An attachment of an owner message as the API shows it (no bytes, no text).
/// </summary>
public sealed record AttachmentResponse(Guid Id, string FileName, AttachmentKind Kind, long SizeBytes, bool Truncated);

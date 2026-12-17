// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// One message of the conversation, verbatim: an owner text (with the files attached to it) or a question of Pennino (no files).
/// </summary>
public sealed record OrderMessageResponse(
    int Round, MessageAuthor Author, string Text, DateTime CreatedUtc, IReadOnlyList<AttachmentResponse> Attachments);

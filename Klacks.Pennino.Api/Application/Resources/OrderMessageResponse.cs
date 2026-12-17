// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// One message of the conversation, verbatim: an owner text or a question of Pennino.
/// </summary>
public sealed record OrderMessageResponse(int Round, MessageAuthor Author, string Text, DateTime CreatedUtc);

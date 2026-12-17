// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// One message of an order's conversation, oldest first: an owner text or a question of Pennino.
/// </summary>
public sealed record ConversationEntry(MessageAuthor Author, string Text);

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// One message of an order's conversation, oldest first: an owner text or a question of Dictor.
/// </summary>
public sealed record ConversationEntry(MessageAuthor Author, string Text);

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// The outcome of one round before it is stored: a question of Dictor, or a draft whose files are already on disk.
/// </summary>
public sealed record RoundResult(string? Question, BuiltDraft? Draft);

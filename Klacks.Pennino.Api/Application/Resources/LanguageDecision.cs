// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The language a document must have, decided by <see cref="Services.DocumentLanguageRule"/>.
/// </summary>
/// <param name="Language">The document language, one Pennino offers; null when the model decides (recipient in a country with several languages)</param>
/// <param name="Fallback">The language that was asked for or that the recipient speaks when Pennino does not offer it (the document is then English); null otherwise</param>
public sealed record LanguageDecision(string? Language, string? Fallback);

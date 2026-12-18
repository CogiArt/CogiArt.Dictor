// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The document language read from a draft answer by <see cref="Services.PlanLanguageReader"/>.
/// </summary>
/// <param name="Language">The document language of the draft</param>
/// <param name="Fallback">The language Pennino could not offer (the document is then English); null when none</param>
/// <param name="Expected">The language the language rule expected when the last answer kept another offered language; null when the draft follows the rule</param>
public sealed record PlanLanguage(string Language, string? Fallback, string? Expected);

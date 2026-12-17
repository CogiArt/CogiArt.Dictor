// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// What a draft is made from: the template, the document language, the validated fields and the Markdown body.
/// </summary>
/// <param name="TemplateKey">A key of the catalogue</param>
/// <param name="Language">de or en</param>
/// <param name="Fields">The validated fields (offer totals already computed by the server)</param>
/// <param name="Body">The body in Markdown (Pennino's dialect for Word templates, the file text for Markdown)</param>
/// <param name="ComposedBy">Verbatim or Model</param>
public sealed record DraftPlan(string TemplateKey, string Language, DraftFields Fields, string Body, ComposerKind ComposedBy);

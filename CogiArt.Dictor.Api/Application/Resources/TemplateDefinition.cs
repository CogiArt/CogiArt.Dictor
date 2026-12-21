// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// One template of the catalogue.
/// </summary>
/// <param name="Key">The template key</param>
/// <param name="Format">The file the template makes</param>
/// <param name="ModelDescription">What the template is for and which fields it has, told to the model</param>
/// <param name="RequiredFields">The field names the model must fill (camelCase, as in the JSON answer)</param>
/// <param name="OptionalFields">The further field names the template uses; any other field of an answer is dropped</param>
/// <param name="VerbatimAllowed">True when the owner's text can be taken as it is into this template</param>
/// <param name="FallbackFileName">The file name stem when the draft has no usable subject or title</param>
public sealed record TemplateDefinition(
    string Key,
    DraftFormat Format,
    string ModelDescription,
    IReadOnlyList<string> RequiredFields,
    IReadOnlyList<string> OptionalFields,
    bool VerbatimAllowed,
    string FallbackFileName);

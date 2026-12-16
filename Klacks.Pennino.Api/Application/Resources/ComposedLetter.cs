// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The texts a composer made for one draft: subject, salutation, closing and the body in Pennino's Markdown dialect.
/// </summary>
/// <param name="Subject">The subject line</param>
/// <param name="Salutation">The salutation line</param>
/// <param name="Closing">The closing line</param>
/// <param name="Body">The body text in Pennino's Markdown dialect</param>
/// <param name="ComposedBy">Which composer wrote the texts in the end</param>
/// <param name="Warning">Why the model's answer was not used as it came; None otherwise</param>
public sealed record ComposedLetter(
    string Subject,
    string Salutation,
    string Closing,
    string Body,
    ComposerKind ComposedBy,
    ComposeWarning Warning);

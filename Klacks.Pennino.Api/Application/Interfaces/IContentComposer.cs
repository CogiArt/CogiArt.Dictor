// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Interfaces;

/// <summary>
/// Makes the texts of a draft (subject, salutation, closing, Markdown body) from an order. A composer never sees a release or a
/// filing.
/// </summary>
public interface IContentComposer
{
    ComposerKind Kind { get; }

    Task<ComposedLetter> ComposeAsync(CompositionRequest request, CancellationToken cancellationToken);
}

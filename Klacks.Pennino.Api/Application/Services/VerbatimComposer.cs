// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Takes the owner's text of the current round as the Markdown body, unchanged; subject, salutation and closing come from the
/// order form.
/// </summary>
public sealed class VerbatimComposer : IContentComposer
{
    public ComposerKind Kind => ComposerKind.Verbatim;

    /// <param name="request">The order and the texts of all rounds</param>
    public Task<ComposedLetter> ComposeAsync(CompositionRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(Compose(request, ComposeWarning.None));

    /// <summary>The verbatim letter, also used as the fallback when a model answer cannot be used.</summary>
    /// <param name="request">The order and the texts of all rounds</param>
    /// <param name="warning">Why the fallback was taken; None for a plain verbatim order</param>
    public static ComposedLetter Compose(CompositionRequest request, ComposeWarning warning) =>
        new(
            request.Order.Subject,
            request.Order.Salutation,
            request.Order.Closing,
            request.CurrentText,
            ComposerKind.Verbatim,
            warning);
}

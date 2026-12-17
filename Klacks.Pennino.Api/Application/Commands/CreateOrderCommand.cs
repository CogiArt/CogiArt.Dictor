// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Commands;

/// <summary>
/// Creates a free order and runs its first round (a question of Pennino or the first draft).
/// </summary>
/// <param name="Text">The order in the owner's own words, or for a verbatim order the finished text</param>
/// <param name="Verbatim">True to take the text as it is into <paramref name="TemplateKey"/>, without the model</param>
/// <param name="TemplateKey">Required for a verbatim order; otherwise an optional preference for the model</param>
public sealed record CreateOrderCommand(string Text, bool Verbatim, string? TemplateKey) : IRequest<Outcome<OrderTurnResponse>>
{
    public override string ToString() => nameof(CreateOrderCommand);
}

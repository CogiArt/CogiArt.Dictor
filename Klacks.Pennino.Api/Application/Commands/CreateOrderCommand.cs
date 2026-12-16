// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Commands;

/// <summary>
/// Creates an order and its first draft.
/// </summary>
/// <param name="TemplateKey">One of the template keys</param>
/// <param name="Fields">The letter fields of the form</param>
/// <param name="UseModel">True when the model writes the text, false when the text is the body as typed</param>
/// <param name="Text">The owner's text</param>
public sealed record CreateOrderCommand(string TemplateKey, OrderLetterFields Fields, bool UseModel, string Text)
    : IRequest<Outcome<DraftResponse>>
{
    public override string ToString() => nameof(CreateOrderCommand);
}

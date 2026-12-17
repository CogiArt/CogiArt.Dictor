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
/// <param name="Attachments">Files attached to the order (model orders only), in the order the owner added them</param>
/// <param name="Via">The external AI tool that sent the text over MCP; null for the owner's own text</param>
public sealed record CreateOrderCommand(
    string Text, bool Verbatim, string? TemplateKey, IReadOnlyList<AttachmentUpload> Attachments, ToolOrigin? Via = null)
    : IRequest<Outcome<OrderTurnResponse>>
{
    public override string ToString() => nameof(CreateOrderCommand);
}

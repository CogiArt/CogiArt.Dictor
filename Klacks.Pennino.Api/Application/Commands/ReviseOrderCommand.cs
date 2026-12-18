// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Commands;

/// <summary>
/// Adds the owner's next text to an order that is not released: the answer to Pennino's question, or a change request for the
/// draft (for a verbatim order the complete new text). Runs the round and answers a question or the new draft.
/// </summary>
/// <param name="OrderId">The order</param>
/// <param name="Text">The owner's text of this round</param>
/// <param name="Attachments">Files attached to this message (model orders only)</param>
/// <param name="Via">The external AI tool that sent the text over MCP; null for the owner's own text</param>
/// <param name="ConfirmInsertedValues">The owner agreed that the values typed in for placeholders of the latest draft go to the model</param>
public sealed record ReviseOrderCommand(
    Guid OrderId, string Text, IReadOnlyList<AttachmentUpload> Attachments, ToolOrigin? Via = null, bool ConfirmInsertedValues = false)
    : IRequest<Outcome<OrderTurnResponse>>
{
    public override string ToString() => $"{nameof(ReviseOrderCommand)} {OrderId}";
}

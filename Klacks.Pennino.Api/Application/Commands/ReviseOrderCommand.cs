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
public sealed record ReviseOrderCommand(Guid OrderId, string Text, IReadOnlyList<AttachmentUpload> Attachments)
    : IRequest<Outcome<OrderTurnResponse>>
{
    public override string ToString() => $"{nameof(ReviseOrderCommand)} {OrderId}";
}

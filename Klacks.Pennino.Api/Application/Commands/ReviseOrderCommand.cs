// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Commands;

/// <summary>
/// Adds a round to an open order: a new text and a new draft; the draft awaiting release so far is superseded. A letter field or
/// the model switch that is null keeps its value.
/// </summary>
/// <param name="OrderId">The order</param>
/// <param name="Text">The owner's text of this round (the new body, or for the model an instruction)</param>
public sealed record ReviseOrderCommand(
    Guid OrderId,
    string Text,
    string? Subject,
    string? Sender,
    string? Recipient,
    string? Place,
    string? Salutation,
    string? Closing,
    string? Signature,
    bool? UseModel) : IRequest<Outcome<DraftResponse>>
{
    public override string ToString() => $"{nameof(ReviseOrderCommand)} {OrderId}";
}

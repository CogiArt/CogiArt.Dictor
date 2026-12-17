// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Orders;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Applies the outcome of a round to an order before it is stored: the owner's message, Pennino's question as a second message of
/// the same round, the new state (AwaitingAnswer after a question, Open after a draft) and the list title (the draft's subject). An
/// owner text that an external AI tool sent over MCP gets the tool's origin marker.
/// </summary>
public static class OrderTurns
{
    /// <param name="order">The order, changed in place</param>
    /// <param name="result">The outcome of the round</param>
    /// <param name="ownerText">The owner's text of the round</param>
    /// <param name="via">The tool that sent the owner's text; null for the owner's own text</param>
    /// <param name="nowUtc">The time of the messages</param>
    public static List<OrderMessage> Apply(Order order, RoundResult result, string ownerText, ToolOrigin? via, DateTime nowUtc)
    {
        var owner = Message(order.Id, MessageAuthor.Owner, ownerText, nowUtc);
        owner.ViaTokenId = via?.TokenId;
        owner.ViaTokenLabel = via?.Label;
        owner.ViaTokenSuffix = via?.DisplaySuffix;
        var messages = new List<OrderMessage> { owner };
        if (result.Question is { } question)
        {
            messages.Add(Message(order.Id, MessageAuthor.Pennino, question, nowUtc));
            order.State = OrderState.AwaitingAnswer;
            return messages;
        }

        order.State = OrderState.Open;
        if (result.Draft!.Draft.Subject is { Length: > 0 } subject)
        {
            order.Subject = subject;
        }

        return messages;
    }

    /// <param name="order">The stored order</param>
    /// <param name="round">The round that was stored</param>
    /// <param name="result">The outcome of the round</param>
    /// <param name="attachments">The attachments stored with the owner's message of the round</param>
    public static OrderTurnResponse Response(Order order, int round, RoundResult result, IReadOnlyList<PendingAttachment> attachments) =>
        new(
            order.Id,
            order.State,
            round,
            result.Question,
            result.Draft is { } built
                ? OrderResponses.ToDraft(built.Draft, built.Files.Single(file => file.Kind == DraftFiles.PrimaryKind(built.Draft.Format)), null)
                : null,
            attachments.Select(item => OrderResponses.ToAttachment(item.Attachment)).ToList());

    private static OrderMessage Message(Guid orderId, MessageAuthor author, string text, DateTime nowUtc) =>
        new() { Id = Guid.NewGuid(), OrderId = orderId, Author = author, Text = text, CreatedUtc = nowUtc };
}

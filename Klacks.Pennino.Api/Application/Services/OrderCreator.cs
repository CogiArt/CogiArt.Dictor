// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Orders;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Tells whether an order was created with a given MCP token: its first owner text (round 1) carries that token's id. An order the
/// owner started in Pennino, or another token, is not created by the token.
/// </summary>
public static class OrderCreator
{
    private const int FirstRound = 1;

    /// <param name="messages">The messages of the order</param>
    /// <param name="tokenId">The token</param>
    public static bool IsToken(IEnumerable<OrderMessage> messages, Guid tokenId) =>
        messages.FirstOrDefault(message => message.Round == FirstRound && message.Author == MessageAuthor.Owner)?.ViaTokenId == tokenId;
}

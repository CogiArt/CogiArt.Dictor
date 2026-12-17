// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Reads one order with its texts, their attachments and its drafts. With <see cref="GetOrderQuery.CreatedViaTokenId"/> the order is
/// found only when its first owner text came over MCP with that token; any other order answers null, as an unknown one does.
/// </summary>
/// <param name="orders">Reads the order and its texts</param>
/// <param name="drafts">Reads its drafts</param>
public sealed class GetOrderQueryHandler(IOrderRepository orders, IDraftRepository drafts) : IRequestHandler<GetOrderQuery, OrderDetailResponse?>
{
    private const int FirstRound = 1;

    public async Task<OrderDetailResponse?> Handle(GetOrderQuery request, CancellationToken cancellationToken)
    {
        var order = await orders.FindAsync(request.OrderId, cancellationToken);
        if (order is null)
        {
            return null;
        }

        var messages = await orders.ListMessagesAsync(order.Id, cancellationToken);
        if (request.CreatedViaTokenId is { } tokenId
            && messages.FirstOrDefault(message => message.Round == FirstRound && message.Author == MessageAuthor.Owner)?.ViaTokenId != tokenId)
        {
            return null;
        }

        var attachments = await orders.ListAttachmentsAsync(order.Id, cancellationToken);
        var orderDrafts = await drafts.ListByOrderAsync(order.Id, cancellationToken);
        return OrderResponses.ToDetail(order, messages, attachments, orderDrafts);
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Orders;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Lists the orders, newest first, each with its latest draft, the origin marker of its first owner text and, while it awaits an
/// answer, Pennino's question of the current round. With <see cref="GetOrdersQuery.CreatedViaTokenId"/> only the orders whose first
/// owner text came over MCP with that token are listed.
/// </summary>
/// <param name="orders">Reads the orders and their first texts and questions</param>
/// <param name="drafts">Reads the latest drafts</param>
public sealed class GetOrdersQueryHandler(IOrderRepository orders, IDraftRepository drafts)
    : IRequestHandler<GetOrdersQuery, IReadOnlyList<OrderSummaryResponse>>
{
    private const int FirstRound = 1;

    public async Task<IReadOnlyList<OrderSummaryResponse>> Handle(GetOrdersQuery request, CancellationToken cancellationToken)
    {
        var list = await orders.ListAsync(cancellationToken);
        var messages = await orders.ListSummaryMessagesAsync(list.Select(order => order.Id).ToList(), cancellationToken);
        var openings = messages
            .Where(message => message.Round == FirstRound && message.Author == MessageAuthor.Owner)
            .ToDictionary(message => message.OrderId);
        var visible = list
            .Where(order => request.CreatedViaTokenId is not { } tokenId
                || (openings.TryGetValue(order.Id, out var opening) && opening.ViaTokenId == tokenId))
            .ToList();
        var latest = await drafts.LatestByOrderAsync(visible.Select(order => order.Id).ToList(), cancellationToken);
        return visible
            .Select(order => OrderResponses.ToSummary(
                order, latest.GetValueOrDefault(order.Id), openings.GetValueOrDefault(order.Id), PendingQuestion(order, messages)))
            .ToList();
    }

    private static string? PendingQuestion(Order order, IEnumerable<OrderMessage> messages) =>
        order.State == OrderState.AwaitingAnswer
            ? messages.FirstOrDefault(message =>
                message.OrderId == order.Id && message.Author == MessageAuthor.Pennino && message.Round == order.CurrentRound)?.Text
            : null;
}

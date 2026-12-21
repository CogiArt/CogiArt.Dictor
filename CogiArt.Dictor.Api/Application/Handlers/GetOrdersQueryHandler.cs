// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Queries;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Orders;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Handlers;

/// <summary>
/// Lists the orders, newest first, each with its latest draft, the origin marker of its first owner text and, while it awaits an
/// answer, Dictor's question of the current round. The token filter (<see cref="GetOrdersQuery.CreatedViaTokenId"/>: only the orders
/// whose first owner text came over MCP with that token), the state filter and the limit run in the database query, so a token never
/// loads orders it may not see.
/// </summary>
/// <param name="orders">Reads the orders and their first texts and questions</param>
/// <param name="drafts">Reads the latest drafts</param>
public sealed class GetOrdersQueryHandler(IOrderRepository orders, IDraftRepository drafts)
    : IRequestHandler<GetOrdersQuery, IReadOnlyList<OrderSummaryResponse>>
{
    private const int FirstRound = 1;

    public async Task<IReadOnlyList<OrderSummaryResponse>> Handle(GetOrdersQuery request, CancellationToken cancellationToken)
    {
        var visible = await orders.ListAsync(new OrderListFilter(request.CreatedViaTokenId, request.IncludeReleased, request.Limit), cancellationToken);
        var messages = await orders.ListSummaryMessagesAsync(visible.Select(order => order.Id).ToList(), cancellationToken);
        var openings = messages
            .Where(message => message.Round == FirstRound && message.Author == MessageAuthor.Owner)
            .ToDictionary(message => message.OrderId);
        var latest = await drafts.LatestByOrderAsync(visible.Select(order => order.Id).ToList(), cancellationToken);
        return visible
            .Select(order => OrderResponses.ToSummary(
                order, latest.GetValueOrDefault(order.Id), openings.GetValueOrDefault(order.Id), PendingQuestion(order, messages)))
            .ToList();
    }

    private static string? PendingQuestion(Order order, IEnumerable<OrderMessage> messages) =>
        order.State == OrderState.AwaitingAnswer
            ? messages.FirstOrDefault(message =>
                message.OrderId == order.Id && message.Author == MessageAuthor.Dictor && message.Round == order.CurrentRound)?.Text
            : null;
}

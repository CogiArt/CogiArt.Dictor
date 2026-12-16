// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Handlers;

/// <summary>
/// Lists the orders, newest first, each with its latest draft.
/// </summary>
/// <param name="orders">Reads the orders</param>
/// <param name="drafts">Reads the latest drafts</param>
public sealed class GetOrdersQueryHandler(IOrderRepository orders, IDraftRepository drafts)
    : IRequestHandler<GetOrdersQuery, IReadOnlyList<OrderSummaryResponse>>
{
    public async Task<IReadOnlyList<OrderSummaryResponse>> Handle(GetOrdersQuery request, CancellationToken cancellationToken)
    {
        var list = await orders.ListAsync(cancellationToken);
        var latest = await drafts.LatestByOrderAsync(list.Select(order => order.Id).ToList(), cancellationToken);
        return list.Select(order => OrderResponses.ToSummary(order, latest.GetValueOrDefault(order.Id))).ToList();
    }
}

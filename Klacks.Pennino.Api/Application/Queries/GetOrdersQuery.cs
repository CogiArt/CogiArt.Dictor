// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Queries;

/// <summary>
/// Lists the orders, newest first, each with its latest draft, its origin marker and Pennino's open question. The filters and the
/// limit are applied in the database query.
/// </summary>
/// <param name="CreatedViaTokenId">When set, only the orders whose first owner text came over MCP with this token</param>
/// <param name="IncludeReleased">False to leave out released orders</param>
/// <param name="Limit">The most orders; null for all</param>
public sealed record GetOrdersQuery(Guid? CreatedViaTokenId = null, bool IncludeReleased = true, int? Limit = null)
    : IRequest<IReadOnlyList<OrderSummaryResponse>>;

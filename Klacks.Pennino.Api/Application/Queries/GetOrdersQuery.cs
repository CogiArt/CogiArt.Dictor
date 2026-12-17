// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Queries;

/// <summary>
/// Lists the orders, newest first, each with its latest draft, its origin marker and Pennino's open question.
/// </summary>
/// <param name="CreatedViaTokenId">When set, only the orders whose first owner text came over MCP with this token</param>
public sealed record GetOrdersQuery(Guid? CreatedViaTokenId = null) : IRequest<IReadOnlyList<OrderSummaryResponse>>;

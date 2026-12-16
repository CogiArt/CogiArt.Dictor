// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Queries;

/// <summary>
/// Lists all orders, newest first, each with its latest draft.
/// </summary>
public sealed record GetOrdersQuery : IRequest<IReadOnlyList<OrderSummaryResponse>>;

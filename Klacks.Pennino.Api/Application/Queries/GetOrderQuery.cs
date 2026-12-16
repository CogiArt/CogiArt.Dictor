// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Infrastructure.Mediator;

namespace Klacks.Pennino.Api.Application.Queries;

/// <summary>
/// Reads one order with its texts and drafts.
/// </summary>
/// <param name="OrderId">The order</param>
public sealed record GetOrderQuery(Guid OrderId) : IRequest<OrderDetailResponse?>;

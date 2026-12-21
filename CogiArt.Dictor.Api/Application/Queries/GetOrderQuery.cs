// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Infrastructure.Mediator;

namespace CogiArt.Dictor.Api.Application.Queries;

/// <summary>
/// Reads one order with its texts and drafts.
/// </summary>
/// <param name="OrderId">The order</param>
/// <param name="CreatedViaTokenId">When set, the order is found only when its first owner text came over MCP with this token</param>
public sealed record GetOrderQuery(Guid OrderId, Guid? CreatedViaTokenId = null) : IRequest<OrderDetailResponse?>;

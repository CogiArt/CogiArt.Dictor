// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// Which orders the order list reads from the database.
/// </summary>
/// <param name="CreatedViaTokenId">When set, only the orders whose first owner text came over MCP with this token</param>
/// <param name="IncludeReleased">False to leave out released orders</param>
/// <param name="Limit">The most orders, newest first; null for all</param>
public sealed record OrderListFilter(Guid? CreatedViaTokenId, bool IncludeReleased, int? Limit);

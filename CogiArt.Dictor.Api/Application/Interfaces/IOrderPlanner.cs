// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;

namespace CogiArt.Dictor.Api.Application.Interfaces;

/// <summary>
/// Plans one round of a free order with the configured model: a question to the owner or a validated draft plan. Throws
/// <c>ModelNotConfiguredException</c> without a model and <c>ModelCallFailedException</c> when the call fails or the answer stays
/// invalid after one retry. A planner never sees a release or a filing.
/// </summary>
public interface IOrderPlanner
{
    Task<OrderPlan> PlanAsync(PlanningRequest request, CancellationToken cancellationToken);
}

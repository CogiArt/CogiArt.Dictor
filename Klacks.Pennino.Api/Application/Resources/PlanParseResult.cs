// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// A checked model answer: the plan, or the validation error (English, told to the model on the retry).
/// </summary>
public sealed record PlanParseResult(OrderPlan? Plan, string? Error)
{
    public static PlanParseResult Valid(OrderPlan plan) => new(plan, null);

    public static PlanParseResult Invalid(string error) => new(null, error);
}

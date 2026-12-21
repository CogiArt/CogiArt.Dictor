// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// A checked model answer: the plan, or the validation error (English, told to the model on the retry).
/// </summary>
/// <param name="Plan">The checked plan; null when the answer was refused</param>
/// <param name="Error">The validation error; null when the answer was accepted</param>
/// <param name="IgnoredComputedValues">How many values the model sent into sheet cells that the server computes (logged as a count)</param>
public sealed record PlanParseResult(OrderPlan? Plan, string? Error, int IgnoredComputedValues = 0)
{
    public static PlanParseResult Valid(OrderPlan plan, int ignoredComputedValues = 0) => new(plan, null, ignoredComputedValues);

    public static PlanParseResult Invalid(string error) => new(null, error);
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// The outcome of planning one round: either a question to the owner or a draft plan, never both.
/// </summary>
public sealed record OrderPlan(string? Question, DraftPlan? Draft)
{
    public static OrderPlan Ask(string question) => new(question, null);

    public static OrderPlan Make(DraftPlan draft) => new(null, draft);
}

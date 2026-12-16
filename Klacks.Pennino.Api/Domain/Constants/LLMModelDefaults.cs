// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// Model defaults of a provider call that do not come from the database.
/// </summary>
public static class LLMModelDefaults
{
    public const double DefaultTemperature = 0.7;

    public const int DefaultRequestMaxTokens = 2000;
}

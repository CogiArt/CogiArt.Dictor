// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// Registers Pennino's order planner and the output-token limits it learned per model. Providers, models, keys, the model per task and the HTTP clients that reach a model belong to the
/// LLM area of Klacks.Common (<see cref="PenninoLlmSettings"/>); Pennino builds no HTTP client of its own.
/// </summary>
public static class LlmServicesSetup
{
    public static IServiceCollection AddPenninoLlm(this IServiceCollection services)
    {
        services.AddSingleton<IOutputTokenCaps, OutputTokenCaps>();
        services.AddScoped<IOrderPlanner, LlmOrderPlanner>();
        return services;
    }
}

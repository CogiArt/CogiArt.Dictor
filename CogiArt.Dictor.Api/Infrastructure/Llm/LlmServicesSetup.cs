// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Interfaces;

namespace CogiArt.Dictor.Api.Infrastructure.Llm;

/// <summary>
/// Registers Dictor's order planner and the output-token limits it learned per model. Providers, models, keys, the model per task and the HTTP clients that reach a model belong to the
/// LLM area of CogiArt.Common (<see cref="DictorLlmSettings"/>); Dictor builds no HTTP client of its own.
/// </summary>
public static class LlmServicesSetup
{
    public static IServiceCollection AddDictorLlm(this IServiceCollection services)
    {
        services.AddSingleton<IOutputTokenCaps, OutputTokenCaps>();
        services.AddScoped<IOrderPlanner, LlmOrderPlanner>();
        return services;
    }
}

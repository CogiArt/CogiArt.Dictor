// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Infrastructure.Repositories;

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// Registers the model path: the setting repository, the provider factory, the order planner and the one named HTTP client the
/// providers talk through. That client follows no redirect (a redirect could carry the key header and the order text to another
/// host), uses no proxy, and gives up after <see cref="LlmPlanDefaults.HttpTimeoutSeconds"/> seconds and reads at most
/// <see cref="LlmPlanDefaults.MaxResponseBytes"/> bytes of an answer. Local and private addresses
/// are allowed on purpose: a model on the own computer or in the own network is essential.
/// </summary>
public static class LlmServicesSetup
{
    public static IServiceCollection AddPenninoLlm(this IServiceCollection services)
    {
        services.AddHttpClient(
                LlmProviderFactory.HttpClientName,
                client =>
                {
                    client.Timeout = TimeSpan.FromSeconds(LlmPlanDefaults.HttpTimeoutSeconds);
                    client.MaxResponseContentBufferSize = LlmPlanDefaults.MaxResponseBytes;
                })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false });
        services.AddScoped<ILlmSettingsRepository, LlmSettingsRepository>();
        services.AddScoped<ILlmProviderFactory, LlmProviderFactory>();
        services.AddScoped<IOrderPlanner, LlmOrderPlanner>();
        return services;
    }
}

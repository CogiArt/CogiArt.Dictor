// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Services.Assistant.Providers;

public interface ILLMProvider
{
    string ProviderId { get; }

    string ProviderName { get; }

    void Configure(Models.Assistant.LLMProvider providerConfig);

    Task<LLMProviderResponse> ProcessAsync(LLMProviderRequest request, CancellationToken cancellationToken = default);
}

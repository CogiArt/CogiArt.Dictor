// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Models;
using Klacks.Pennino.Api.Domain.Services.Assistant.Providers;

namespace Klacks.Pennino.Tests.Llm;

/// <summary>
/// Hands out a fixed provider (or none, as without a configured model).
/// </summary>
/// <param name="provider">The provider; null means "no model configured"</param>
internal sealed class FakeLlmProviderFactory(ILLMProvider? provider) : ILlmProviderFactory
{
    internal const string ModelName = "fake-model";

    public Task<ConfiguredLlm?> ResolveAsync(CancellationToken cancellationToken) =>
        Task.FromResult(provider is null ? null : new ConfiguredLlm(provider, ModelName));
}

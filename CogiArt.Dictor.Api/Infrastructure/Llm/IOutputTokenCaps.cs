// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Infrastructure.Llm;

/// <summary>
/// The output-token limit the planning call asks a model for: <see cref="LlmPlanDefaults.MaxTokens"/> until a model has refused it and
/// accepted <see cref="LlmPlanDefaults.FallbackMaxTokens"/>, then that lower limit for the lifetime of the process.
/// </summary>
public interface IOutputTokenCaps
{
    /// <param name="providerId">The id of the provider client</param>
    /// <param name="modelId">The provider-side model id</param>
    int For(string providerId, string modelId);

    /// <param name="providerId">The id of the provider client</param>
    /// <param name="modelId">The provider-side model id</param>
    /// <param name="maxTokens">The limit the model accepted</param>
    void Remember(string providerId, string modelId, int maxTokens);
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using Klacks.Pennino.Api.Domain.Services.Assistant.Providers;

namespace Klacks.Pennino.Api.Infrastructure.Llm.Providers.Base;

/// <summary>
/// Exception thrown when a provider returns a non-success HTTP status for a chat/completions request. Carries the status code and
/// whether the failure is worth retrying, so callers never need the provider's message text.
/// </summary>
/// <param name="message">"{Provider} API error for model {Model}: {status}", without the provider's own text</param>
/// <param name="statusCode">HTTP status code returned by the provider</param>
/// <param name="isTransient">True when the status code indicates a retryable upstream failure (5xx or 429)</param>
public sealed class LLMProviderHttpException(string message, HttpStatusCode statusCode, bool isTransient)
    : InvalidOperationException(message), ITransientProviderFailure
{
    public HttpStatusCode StatusCode { get; } = statusCode;

    public bool IsTransient { get; } = isTransient;
}

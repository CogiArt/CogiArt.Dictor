// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Llm.Clients;
using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Infrastructure.Llm;

/// <summary>
/// Turns the error of a failed call of a CogiArt.Common provider client into Dictor's fixed <see cref="LlmFailureKind"/>. The library
/// reports a failure only with its own fixed English texts (<see cref="LlmProviderErrorTexts"/>) or the type of a transport exception,
/// never the provider's words; the text itself is never passed on or logged, only the kind.
/// </summary>
public static class LlmFailureKinds
{
    private static readonly string[] UnauthorizedTexts =
    [
        LlmProviderErrorTexts.InvalidApiKey,
        LlmProviderErrorTexts.AccessDenied,
        LlmProviderErrorTexts.PaymentRequired,
        LlmProviderErrorTexts.InsufficientCredits,
    ];

    private static readonly string[] NotFoundTexts = [LlmProviderErrorTexts.NotFound, LlmProviderErrorTexts.ModelNotAvailable];

    private static readonly string[] TimeoutTypes = [nameof(TaskCanceledException), nameof(OperationCanceledException), nameof(TimeoutException)];

    /// <param name="error">The error text of a failed response; null or empty counts as a provider error</param>
    public static LlmFailureKind Of(string? error)
    {
        if (string.IsNullOrEmpty(error))
        {
            return LlmFailureKind.ProviderError;
        }

        if (ContainsAny(error, UnauthorizedTexts))
        {
            return LlmFailureKind.Unauthorized;
        }

        if (ContainsAny(error, NotFoundTexts))
        {
            return LlmFailureKind.NotFound;
        }

        if (error.Contains(LlmProviderErrorTexts.RateLimitExceeded, StringComparison.Ordinal))
        {
            return LlmFailureKind.RateLimited;
        }

        if (ContainsAny(error, TimeoutTypes))
        {
            return LlmFailureKind.Timeout;
        }

        return error.Contains(nameof(HttpRequestException), StringComparison.Ordinal) ? LlmFailureKind.Unreachable : LlmFailureKind.ProviderError;
    }

    private static bool ContainsAny(string error, IEnumerable<string> texts) =>
        texts.Any(text => error.Contains(text, StringComparison.Ordinal));
}

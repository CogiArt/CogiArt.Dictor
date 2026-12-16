// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Domain.Exceptions;

/// <summary>
/// The model call failed. Only the kind is kept, never the provider's text.
/// </summary>
/// <param name="kind">Why the call failed</param>
public sealed class ModelCallFailedException(LlmFailureKind kind) : Exception($"The model call failed: {kind}.")
{
    public LlmFailureKind Kind { get; } = kind;
}

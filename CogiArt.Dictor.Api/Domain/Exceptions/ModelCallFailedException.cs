// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Domain.Exceptions;

/// <summary>
/// The model call failed. Only the kind is kept, never the provider's text.
/// </summary>
/// <param name="kind">Why the call failed</param>
public sealed class ModelCallFailedException(LlmFailureKind kind) : Exception($"The model call failed: {kind}.")
{
    public LlmFailureKind Kind { get; } = kind;
}

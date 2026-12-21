// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Domain.Exceptions;

/// <summary>
/// A rendered document failed the Open XML validation; it must never be stored or shown.
/// </summary>
/// <param name="errors">The first validation errors, each as one line</param>
/// <param name="totalErrorCount">The number of all validation errors</param>
public sealed class DocumentValidationException(IReadOnlyList<string> errors, int totalErrorCount)
    : Exception($"The rendered document has {totalErrorCount} Open XML validation error(s): {string.Join(" | ", errors)}")
{
    public IReadOnlyList<string> Errors { get; } = errors;

    public int TotalErrorCount { get; } = totalErrorCount;
}

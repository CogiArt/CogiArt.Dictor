// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// The heading levels a document block may have (<see cref="MinHeadingLevel"/> to <see cref="MaxHeadingLevel"/>) and the default
/// first number of a numbered list.
/// </summary>
public static class DocumentBlockLimits
{
    public const int MinHeadingLevel = 1;
    public const int MaxHeadingLevel = 3;
    public const int FirstListNumber = 1;
}

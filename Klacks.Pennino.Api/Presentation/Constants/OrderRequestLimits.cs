// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Presentation.Constants;

/// <summary>
/// Size limit of an order or revision body: 20000 characters of text and seven fields of 2000 characters need at most about
/// 136 KB in UTF-8 (four bytes per character in the worst case), so a bigger body is refused before it is read.
/// </summary>
public static class OrderRequestLimits
{
    public const int MaxBodyBytes = 256 * 1024;
    public const int MaxHashInputLength = 128;
}

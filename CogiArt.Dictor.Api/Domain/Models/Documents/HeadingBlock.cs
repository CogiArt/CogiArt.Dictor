// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Constants;

namespace CogiArt.Dictor.Api.Domain.Models.Documents;

/// <summary>
/// A heading of level <see cref="DocumentBlockLimits.MinHeadingLevel"/> to <see cref="DocumentBlockLimits.MaxHeadingLevel"/>.
/// </summary>
/// <param name="Level">The heading level, 1 is the highest</param>
/// <param name="Runs">The formatted text of the heading</param>
public sealed record HeadingBlock(int Level, IReadOnlyList<InlineRun> Runs) : DocumentBlock;

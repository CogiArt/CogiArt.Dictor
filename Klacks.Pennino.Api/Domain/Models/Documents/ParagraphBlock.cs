// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Models.Documents;

/// <summary>
/// A paragraph of body text.
/// </summary>
/// <param name="Runs">The formatted text of the paragraph</param>
public sealed record ParagraphBlock(IReadOnlyList<InlineRun> Runs) : DocumentBlock;

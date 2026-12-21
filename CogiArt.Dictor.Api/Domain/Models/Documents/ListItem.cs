// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Domain.Models.Documents;

/// <summary>
/// One item of a bullet or numbered list.
/// </summary>
/// <param name="Runs">The formatted text of the item</param>
public sealed record ListItem(IReadOnlyList<InlineRun> Runs);

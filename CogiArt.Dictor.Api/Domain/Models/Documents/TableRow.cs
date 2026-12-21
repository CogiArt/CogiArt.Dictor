// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Domain.Models.Documents;

/// <summary>
/// One table row; every cell is a list of formatted runs.
/// </summary>
/// <param name="Cells">The cells from left to right</param>
public sealed record TableRow(IReadOnlyList<IReadOnlyList<InlineRun>> Cells);

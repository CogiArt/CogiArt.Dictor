// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Models.Documents;

/// <summary>
/// A table with one header row; every body row has as many cells as the header.
/// </summary>
/// <param name="Header">The header row, which sets the number of columns</param>
/// <param name="Rows">The body rows</param>
public sealed record TableBlock(TableRow Header, IReadOnlyList<TableRow> Rows) : DocumentBlock;

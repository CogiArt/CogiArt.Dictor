// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// One checked sheet of an Excel draft: its name, its columns and its data rows. Every row has exactly one cell per column; an empty
/// cell is null. Totals are not part of the plan: the server computes them when it builds the workbook.
/// </summary>
/// <param name="Name">The sheet tab name (Excel rules: at most 31 characters, none of <c>[]:*?/\</c>, unique in the workbook)</param>
/// <param name="Columns">The columns, left to right</param>
/// <param name="Rows">The data rows, top to bottom</param>
public sealed record SheetPlan(string Name, IReadOnlyList<SheetColumn> Columns, IReadOnlyList<IReadOnlyList<SheetCell?>> Rows);

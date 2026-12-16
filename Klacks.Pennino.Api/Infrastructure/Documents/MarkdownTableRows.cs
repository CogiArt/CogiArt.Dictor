// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text;

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// Reads the lines of a GitHub pipe table: a row starts with <c>|</c>, cells are separated by unescaped <c>|</c> (an escaped
/// <c>\|</c> stays in the cell for the inline parser), and the line under the header holds only dashes and colons per cell.
/// </summary>
internal static class MarkdownTableRows
{
    /// <param name="trimmedLine">A line without leading and trailing blanks</param>
    internal static bool IsRow(string trimmedLine) =>
        trimmedLine.Length > 0 && trimmedLine[0] == MarkdownSyntax.TableCellSeparator;

    /// <param name="trimmedLine">A line without leading and trailing blanks</param>
    internal static bool IsSeparator(string trimmedLine)
    {
        if (!IsRow(trimmedLine))
        {
            return false;
        }

        var cells = SplitCells(trimmedLine);
        return cells.Count > 0 && cells.All(IsRuleCell);
    }

    /// <param name="trimmedLine">A table row without leading and trailing blanks</param>
    /// <returns>The trimmed cell texts with their inline markup</returns>
    internal static IReadOnlyList<string> SplitCells(string trimmedLine)
    {
        var cells = new List<string>();
        var cell = new StringBuilder();
        var index = 1;
        while (index < trimmedLine.Length)
        {
            var character = trimmedLine[index];
            if (character == MarkdownSyntax.EscapeMarker && index + 1 < trimmedLine.Length)
            {
                cell.Append(character).Append(trimmedLine[index + 1]);
                index += 2;
                continue;
            }

            if (character == MarkdownSyntax.TableCellSeparator)
            {
                cells.Add(cell.ToString().Trim());
                cell.Clear();
                index++;
                continue;
            }

            cell.Append(character);
            index++;
        }

        var last = cell.ToString().Trim();
        if (last.Length > 0)
        {
            cells.Add(last);
        }

        return cells;
    }

    private static bool IsRuleCell(string cell)
    {
        var rule = cell.Trim(MarkdownSyntax.TableAlignmentMarker);
        return rule.Length > 0 && rule.All(character => character == MarkdownSyntax.TableRuleMarker);
    }
}

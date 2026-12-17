// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// The output caps of the MCP tools. <see cref="CutAtParagraph"/> shortens a draft body or a message to a limit at the last paragraph
/// (or, without one, line) boundary inside it, never inside a surrogate pair. <see cref="Cut"/> is the last net over a whole result: a
/// text over <see cref="McpDefaults.MaxResultChars"/> characters is cut and gets the fixed notice <see cref="McpServerTexts.Truncated"/>
/// (the JSON is then incomplete; only a very large sheet reaches it).
/// </summary>
public static class McpResultCap
{
    private const string ParagraphBreak = "\n\n";
    private const char LineBreak = '\n';

    /// <param name="text">A body or message text</param>
    /// <param name="maxChars">The most characters to keep</param>
    /// <param name="truncated">True when the text was cut</param>
    public static string CutAtParagraph(string text, int maxChars, out bool truncated)
    {
        truncated = text.Length > maxChars;
        if (!truncated)
        {
            return text;
        }

        var head = SafeText.Cut(text, maxChars);
        var paragraph = head.LastIndexOf(ParagraphBreak, StringComparison.Ordinal);
        if (paragraph > 0)
        {
            return head[..paragraph];
        }

        var line = head.LastIndexOf(LineBreak);
        return line > 0 ? head[..line] : head;
    }

    /// <param name="text">The whole result text</param>
    public static string Cut(string text) =>
        text.Length <= McpDefaults.MaxResultChars ? text : SafeText.Cut(text, McpDefaults.MaxResultChars) + McpServerTexts.Truncated;
}

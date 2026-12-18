// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Services;

namespace Klacks.Pennino.Api.Application.Mcp;

/// <summary>
/// Shortens a draft body or a message for an MCP answer to a limit at the last paragraph (or, without one, line) boundary inside it,
/// never inside a surrogate pair. The last net over a whole result is the library's cap.
/// </summary>
public static class McpTextCut
{
    private const string ParagraphBreak = "\n\n";
    private const char LineBreak = '\n';

    /// <param name="text">A body or message text</param>
    /// <param name="maxChars">The most characters to keep</param>
    /// <param name="truncated">True when the text was cut</param>
    public static string AtParagraph(string text, int maxChars, out bool truncated)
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
}

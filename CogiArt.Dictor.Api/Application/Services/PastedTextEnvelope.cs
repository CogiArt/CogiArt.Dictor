// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.RegularExpressions;
using CogiArt.Dictor.Api.Application.Constants;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Takes the lines Ratio puts around pasted text out of a text that becomes a document word for word: the opening mark, the notice right
/// below it and the closing mark with the same code, each on a line of its own. Every other character stays, line ends included; a form
/// that differs in anything stays whole.
/// </summary>
public static class PastedTextEnvelope
{
    private const string InnerText = "text";

    private static readonly Regex Envelope = new(
        @"^<<pasted-text (?<code>[0-9a-f]{16})>>\r?\n" + Regex.Escape(PastedTextMarks.Notice)
        + @"\r?\n(?<text>[\s\S]*?)\r?\n<</pasted-text \k<code>>>(?=\r?\n|\z)",
        RegexOptions.CultureInvariant | RegexOptions.Multiline);

    /// <param name="text">The owner's text of the round</param>
    public static string Remove(string text) => Envelope.Replace(text, match => match.Groups[InnerText].Value);
}

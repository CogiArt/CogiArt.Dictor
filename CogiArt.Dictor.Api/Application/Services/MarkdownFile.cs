// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Makes the bytes of a Markdown draft deterministic: line feeds only, no byte order mark, no trailing blanks at the end of the text,
/// exactly one final line feed, UTF-8. The same text always gives the same bytes and the same SHA-256.
/// </summary>
public static class MarkdownFile
{
    private const string LineFeed = "\n";
    private const char ByteOrderMark = '﻿';

    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <param name="text">The Markdown text from the model or the owner</param>
    public static string Normalize(string text) =>
        text.TrimStart(ByteOrderMark).ReplaceLineEndings(LineFeed).TrimEnd() + LineFeed;

    /// <param name="normalizedText">A text returned by <see cref="Normalize"/></param>
    public static byte[] Bytes(string normalizedText) => Utf8WithoutBom.GetBytes(normalizedText);
}

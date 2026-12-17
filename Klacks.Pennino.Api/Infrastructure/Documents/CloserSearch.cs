// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// Finds the closing marker of an inline span in one text and remembers every answer. The scan from a position depends only on the
/// text from there on (escapes are skipped, a closer needs a non-blank before it), so every position a scan passed shares its result;
/// each position is scanned at most once per marker and a line full of unmatched markers stays linear.
/// </summary>
/// <param name="text">The text the parser works on</param>
internal sealed class CloserSearch(string text)
{
    private const int Unknown = -2;
    private const int NotFound = -1;

    private readonly Dictionary<string, int[]> _answers = new(StringComparer.Ordinal);

    /// <param name="marker">The marker of the span (<c>**</c>, <c>__</c> or <c>*</c>)</param>
    /// <param name="from">The first position that may hold the closer</param>
    /// <returns>The index of the closer, or -1 when there is none</returns>
    internal int Find(string marker, int from)
    {
        if (!_answers.TryGetValue(marker, out var answers))
        {
            answers = new int[text.Length + 1];
            Array.Fill(answers, Unknown);
            _answers[marker] = answers;
        }

        var visited = new List<int>();
        var index = from;
        int result;
        while (true)
        {
            if (index >= text.Length)
            {
                result = NotFound;
                break;
            }

            if (answers[index] != Unknown)
            {
                result = answers[index];
                break;
            }

            visited.Add(index);
            var step = marker.Length == 1 ? SingleStep(index) : DoubleStep(index, marker);
            if (step.Closer is { } closer)
            {
                result = closer;
                break;
            }

            index = step.Next;
        }

        foreach (var position in visited)
        {
            answers[position] = result;
        }

        return result;
    }

    private (int? Closer, int Next) DoubleStep(int index, string marker)
    {
        if (index > text.Length - marker.Length)
        {
            return (null, text.Length);
        }

        if (IsEscape(index))
        {
            return (null, index + 2);
        }

        var followedBySameCharacter = index + marker.Length < text.Length && text[index + marker.Length] == marker[0];
        return text.AsSpan(index).StartsWith(marker, StringComparison.Ordinal)
            && !followedBySameCharacter
            && !char.IsWhiteSpace(text[index - 1])
            ? (index, index)
            : (null, index + 1);
    }

    private (int? Closer, int Next) SingleStep(int index)
    {
        var marker = MarkdownSyntax.ItalicMarker[0];
        if (IsEscape(index))
        {
            return (null, index + 2);
        }

        if (text[index] != marker)
        {
            return (null, index + 1);
        }

        var runLength = 1;
        while (index + runLength < text.Length && text[index + runLength] == marker)
        {
            runLength++;
        }

        if (runLength == MarkdownSyntax.BoldMarker.Length)
        {
            return (null, index + runLength);
        }

        return !char.IsWhiteSpace(text[index - 1]) ? (index + runLength - 1, index) : (null, index + runLength);
    }

    private bool IsEscape(int index) =>
        text[index] == MarkdownSyntax.EscapeMarker
        && index + 1 < text.Length
        && MarkdownSyntax.EscapableCharacters.Contains(text[index + 1]);
}

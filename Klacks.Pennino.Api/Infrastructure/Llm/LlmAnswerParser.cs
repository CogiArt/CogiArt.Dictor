// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.RegularExpressions;

namespace Klacks.Pennino.Api.Infrastructure.Llm;

/// <summary>
/// Reads a model answer of the form <c>Subject:</c> / <c>Salutation:</c> / <c>Closing:</c>, blank line, Markdown body, leniently: a
/// code fence around the answer, up to <see cref="MaxPrefaceLines"/> lines of preface, bold labels, blank lines between the header
/// lines, any case and the German labels (Betreff, Anrede, Gruss, Grussformel) are accepted. Without a subject line or without a body
/// the answer cannot be read (null).
/// </summary>
public static partial class LlmAnswerParser
{
    public const int MaxPrefaceLines = 3;

    private const string Fence = "```";
    private const char NewLine = '\n';
    private const char Emphasis = '*';
    private const string LabelGroup = "label";
    private const string ValueGroup = "value";

    /// <param name="answer">The model's answer</param>
    public static ParsedLetterAnswer? Parse(string? answer)
    {
        var lines = Unfence(answer ?? string.Empty).Split(NewLine);
        var first = FirstHeaderLine(lines);
        if (first < 0)
        {
            return null;
        }

        string? subject = null;
        string? salutation = null;
        string? closing = null;
        var index = first;
        for (; index < lines.Length; index++)
        {
            if (lines[index].Trim().Length == 0)
            {
                continue;
            }

            var header = Header().Match(lines[index].Trim().Trim(Emphasis));
            if (!header.Success)
            {
                break;
            }

            var value = header.Groups[ValueGroup].Value.Trim().Trim(Emphasis).Trim();
            switch (header.Groups[LabelGroup].Value.ToLowerInvariant())
            {
                case "subject" or "betreff":
                    subject = value;
                    break;
                case "salutation" or "anrede":
                    salutation = value;
                    break;
                default:
                    closing = value;
                    break;
            }
        }

        var body = string.Join(NewLine, lines[index..]).Trim();
        return string.IsNullOrWhiteSpace(subject) || body.Length == 0 ? null : new ParsedLetterAnswer(subject, salutation, closing, body);
    }

    private static string Unfence(string answer)
    {
        var text = answer.ReplaceLineEndings(NewLine.ToString()).Trim();
        if (text.StartsWith(Fence, StringComparison.Ordinal))
        {
            var firstBreak = text.IndexOf(NewLine);
            text = firstBreak < 0 ? string.Empty : text[(firstBreak + 1)..];
        }

        if (text.EndsWith(Fence, StringComparison.Ordinal))
        {
            text = text[..^Fence.Length];
        }

        return text.Trim();
    }

    private static int FirstHeaderLine(string[] lines)
    {
        var preface = 0;
        for (var index = 0; index < lines.Length && preface <= MaxPrefaceLines; index++)
        {
            var line = lines[index].Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (Header().IsMatch(line.Trim(Emphasis)))
            {
                return index;
            }

            preface++;
        }

        return -1;
    }

    [GeneratedRegex(
        @"^(?<label>subject|betreff|salutation|anrede|closing|gruss|grussformel|grußformel)\s*\**\s*:\s*\**(?<value>.*)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Header();
}

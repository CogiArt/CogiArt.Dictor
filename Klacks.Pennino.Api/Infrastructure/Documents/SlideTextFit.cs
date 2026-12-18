// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// Picks the font size of a text box without measuring glyphs: it wraps the words greedily with a conservative average glyph width of
/// <see cref="AverageGlyphWidthEm"/> em and a line height of <see cref="LineHeightEm"/> em, and returns the largest step whose
/// estimated height fits the box. When no step fits, the smallest one is used (the limits of a deck are sized so that it does).
/// </summary>
internal static class SlideTextFit
{
    public const double AverageGlyphWidthEm = 0.55;
    public const double LineHeightEm = 1.25;

    public static readonly int[] TitleSteps = [32, 28, 24];
    public static readonly int[] CoverTitleSteps = [44, 40, 36];
    public static readonly int[] CoverSubtitleSteps = [24, 20];
    public static readonly int[] SectionTitleSteps = [40, 36, 32];
    public static readonly int[] SectionSubtitleSteps = [20, 18];
    public static readonly int[] BulletSteps = [24, 20, 18, 16];
    public static readonly int[] ColumnSteps = [22, 18, 16];
    public static readonly int[] TableSteps = [16, 14, 12];
    public const int SubLevelReductionPoints = 4;
    public const int ParagraphSpacingPoints = 6;
    public const int NotesFontSize = 12;
    public const int SlideNumberFontSize = 12;

    /// <param name="steps">The font sizes to try, largest first</param>
    /// <param name="fits">Says whether the content fits at a font size</param>
    public static int Choose(IReadOnlyList<int> steps, Func<int, bool> fits)
    {
        foreach (var size in steps)
        {
            if (fits(size))
            {
                return size;
            }
        }

        return steps[^1];
    }

    /// <param name="text">The text of one paragraph</param>
    /// <param name="widthPoints">The width the text may use</param>
    /// <param name="sizePoints">The font size</param>
    /// <returns>The estimated number of lines, at least one</returns>
    public static int Lines(string text, double widthPoints, int sizePoints)
    {
        var perLine = Math.Max(1, (int)Math.Floor(widthPoints / (sizePoints * AverageGlyphWidthEm)));
        var lines = 1;
        var used = 0;
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var length = word.Length;
            var needed = used == 0 ? length : used + 1 + length;
            if (needed <= perLine)
            {
                used = needed;
                continue;
            }

            if (used > 0)
            {
                lines++;
            }

            lines += (length - 1) / perLine;
            used = ((length - 1) % perLine) + 1;
        }

        return lines;
    }

    /// <param name="lines">A number of lines</param>
    /// <param name="sizePoints">The font size</param>
    public static double Height(int lines, int sizePoints) => lines * sizePoints * LineHeightEm;
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using DocumentFormat.OpenXml.Wordprocessing;

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// Builds the named styles of the letter: Normal (Calibri 11 pt), Title for the subject, Heading 1 to 3, List Bullet, List Number,
/// Address for the address blocks and Table Grid for tables.
/// </summary>
internal static class WordStyleSheet
{
    private const int Heading1OutlineLevel = 0;
    private const int Heading2OutlineLevel = 1;
    private const int Heading3OutlineLevel = 2;

    /// <param name="cultureName">The language tag of the text (spelling check), such as "fr-CH"</param>
    internal static Styles Build(string cultureName) =>
        new(
            DocumentDefaults(cultureName),
            NormalStyle(),
            HeadingStyle(WordStyleIds.Title, WordStyleIds.TitleName, WordLayout.TitleFontHalfPoints, null),
            HeadingStyle(WordStyleIds.Heading1, WordStyleIds.Heading1Name, WordLayout.Heading1FontHalfPoints, Heading1OutlineLevel),
            HeadingStyle(WordStyleIds.Heading2, WordStyleIds.Heading2Name, WordLayout.Heading2FontHalfPoints, Heading2OutlineLevel),
            HeadingStyle(WordStyleIds.Heading3, WordStyleIds.Heading3Name, WordLayout.Heading3FontHalfPoints, Heading3OutlineLevel),
            CompactStyle(WordStyleIds.ListBullet, WordStyleIds.ListBulletName, WordLayout.ListItemAfterTwips),
            CompactStyle(WordStyleIds.ListNumber, WordStyleIds.ListNumberName, WordLayout.ListItemAfterTwips),
            CompactStyle(WordStyleIds.Address, WordStyleIds.AddressName, WordLayout.NoSpacingTwips),
            TableGridStyle());

    private static DocDefaults DocumentDefaults(string cultureName) =>
        new(
            new RunPropertiesDefault(
                new RunPropertiesBaseStyle(
                    new RunFonts
                    {
                        Ascii = WordLayout.FontName,
                        HighAnsi = WordLayout.FontName,
                        EastAsia = WordLayout.FontName,
                        ComplexScript = WordLayout.FontName,
                    },
                    new FontSize { Val = WordLayout.BodyFontHalfPoints.ToString() },
                    new FontSizeComplexScript { Val = WordLayout.BodyFontHalfPoints.ToString() },
                    new Languages { Val = cultureName })),
            new ParagraphPropertiesDefault(
                new ParagraphPropertiesBaseStyle(
                    new SpacingBetweenLines
                    {
                        After = WordLayout.ParagraphAfterTwips.ToString(),
                        Line = WordLayout.LineSpacing.ToString(),
                        LineRule = LineSpacingRuleValues.Auto,
                    })));

    private static Style NormalStyle() =>
        new(new StyleName { Val = WordStyleIds.NormalName }, new PrimaryStyle())
        {
            Type = StyleValues.Paragraph,
            StyleId = WordStyleIds.Normal,
            Default = true,
        };

    private static Style HeadingStyle(string styleId, string name, int fontHalfPoints, int? outlineLevel)
    {
        var paragraph = new StyleParagraphProperties(
            new KeepNext(),
            new SpacingBetweenLines
            {
                Before = WordLayout.HeadingBeforeTwips.ToString(),
                After = WordLayout.HeadingAfterTwips.ToString(),
            });
        if (outlineLevel is { } level)
        {
            paragraph.Append(new OutlineLevel { Val = level });
        }

        return new Style(
            new StyleName { Val = name },
            new BasedOn { Val = WordStyleIds.Normal },
            new NextParagraphStyle { Val = WordStyleIds.Normal },
            new PrimaryStyle(),
            paragraph,
            new StyleRunProperties(
                new Bold(),
                new FontSize { Val = fontHalfPoints.ToString() },
                new FontSizeComplexScript { Val = fontHalfPoints.ToString() }))
        {
            Type = StyleValues.Paragraph,
            StyleId = styleId,
        };
    }

    private static Style CompactStyle(string styleId, string name, int afterTwips) =>
        new(
            new StyleName { Val = name },
            new BasedOn { Val = WordStyleIds.Normal },
            new PrimaryStyle(),
            new StyleParagraphProperties(new SpacingBetweenLines { After = afterTwips.ToString() }))
        {
            Type = StyleValues.Paragraph,
            StyleId = styleId,
        };

    private static Style TableGridStyle() =>
        new(
            new StyleName { Val = WordStyleIds.TableGridName },
            new StyleParagraphProperties(new SpacingBetweenLines { After = WordLayout.NoSpacingTwips.ToString() }),
            new StyleTableProperties(
                new TableBorders(
                    new TopBorder { Val = BorderValues.Single, Size = WordLayout.TableBorderEighthPoints },
                    new LeftBorder { Val = BorderValues.Single, Size = WordLayout.TableBorderEighthPoints },
                    new BottomBorder { Val = BorderValues.Single, Size = WordLayout.TableBorderEighthPoints },
                    new RightBorder { Val = BorderValues.Single, Size = WordLayout.TableBorderEighthPoints },
                    new InsideHorizontalBorder { Val = BorderValues.Single, Size = WordLayout.TableBorderEighthPoints },
                    new InsideVerticalBorder { Val = BorderValues.Single, Size = WordLayout.TableBorderEighthPoints }),
                new TableCellMarginDefault(
                    new TableCellLeftMargin { Width = WordLayout.TableCellMarginTwips, Type = TableWidthValues.Dxa },
                    new TableCellRightMargin { Width = WordLayout.TableCellMarginTwips, Type = TableWidthValues.Dxa })))
        {
            Type = StyleValues.Table,
            StyleId = WordStyleIds.TableGrid,
        };
}

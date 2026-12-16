// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// The measures of the letter in Word units: twentieths of a point (twips; 1 cm = 567 twips) for page, margins and spacing, half
/// points for font sizes. A4 portrait with 2.5 cm margins, Calibri 11 pt.
/// </summary>
internal static class WordLayout
{
    internal const int PageWidthTwips = 11906;
    internal const int PageHeightTwips = 16838;
    internal const int MarginTwips = 1417;
    internal const int HeaderFooterDistanceTwips = 709;
    internal const int TextWidthTwips = PageWidthTwips - (2 * MarginTwips);

    internal const string FontName = "Calibri";
    internal const string Language = "de-CH";
    internal const int BodyFontHalfPoints = 22;
    internal const int TitleFontHalfPoints = 26;
    internal const int Heading1FontHalfPoints = 28;
    internal const int Heading2FontHalfPoints = 24;
    internal const int Heading3FontHalfPoints = 22;

    internal const int ParagraphAfterTwips = 160;
    internal const int LineSpacing = 259;
    internal const int ListItemAfterTwips = 60;
    internal const int HeadingBeforeTwips = 240;
    internal const int HeadingAfterTwips = 80;
    internal const int RecipientBeforeTwips = 480;
    internal const int DateLineBeforeTwips = 720;
    internal const int SubjectBeforeTwips = 480;
    internal const int SalutationBeforeTwips = 240;
    internal const int ClosingBeforeTwips = 240;
    internal const int SignatureBeforeTwips = 720;

    internal const int ListIndentTwips = 720;
    internal const int ListHangingTwips = 360;
    internal const string BulletSymbol = "•";
    internal const string NumberedLevelText = "%1.";

    internal const uint TableBorderEighthPoints = 4;
    internal const short TableCellMarginTwips = 108;
    internal const int NoSpacingTwips = 0;
}

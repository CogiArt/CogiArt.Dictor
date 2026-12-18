// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using A = DocumentFormat.OpenXml.Drawing;

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// The theme "Pennino" of a deck: the colour scheme from the shell circle (violet accents, dark text on white, a light violet second
/// background), Calibri as heading and body font, and the smallest complete format scheme (three plain fills, lines, empty effects and
/// background fills) that PowerPoint expects. The colours are public so the contrast test can check every text and background pair.
/// </summary>
internal static class PowerPointTheme
{
    public const string Dark1 = "1F1F1F";
    public const string Light1 = "FFFFFF";
    public const string Dark2 = "6A4EAE";
    public const string Light2 = "F4F1FA";
    public const string Accent1 = "7D5FC4";
    public const string Accent2 = "6A4EAE";
    public const string MutedText = "3A3A3A";
    public const string FontName = "Calibri";

    private const string Accent3 = "3E7C8C";
    private const string Accent4 = "B0558A";
    private const string Accent5 = "5A6B2E";
    private const string Accent6 = "8C5A2E";
    private const string ThemeName = "Pennino";
    private const int ThinLineWidthEmu = 6350;
    private const int MediumLineWidthEmu = 12700;
    private const int ThickLineWidthEmu = 19050;
    private const int StyleCount = 3;

    /// <returns>A new theme element (each part needs its own instance)</returns>
    public static A.Theme Build() => new(
        new A.ThemeElements(ColorScheme(), FontScheme(), FormatScheme()),
        new A.ObjectDefaults(),
        new A.ExtraColorSchemeList())
    {
        Name = ThemeName,
    };

    private static A.ColorScheme ColorScheme() => new(
        new A.Dark1Color(new A.RgbColorModelHex { Val = Dark1 }),
        new A.Light1Color(new A.RgbColorModelHex { Val = Light1 }),
        new A.Dark2Color(new A.RgbColorModelHex { Val = Dark2 }),
        new A.Light2Color(new A.RgbColorModelHex { Val = Light2 }),
        new A.Accent1Color(new A.RgbColorModelHex { Val = Accent1 }),
        new A.Accent2Color(new A.RgbColorModelHex { Val = Accent2 }),
        new A.Accent3Color(new A.RgbColorModelHex { Val = Accent3 }),
        new A.Accent4Color(new A.RgbColorModelHex { Val = Accent4 }),
        new A.Accent5Color(new A.RgbColorModelHex { Val = Accent5 }),
        new A.Accent6Color(new A.RgbColorModelHex { Val = Accent6 }),
        new A.Hyperlink(new A.RgbColorModelHex { Val = Accent2 }),
        new A.FollowedHyperlinkColor(new A.RgbColorModelHex { Val = Accent1 }))
    {
        Name = ThemeName,
    };

    private static A.FontScheme FontScheme() => new(
        new A.MajorFont(new A.LatinFont { Typeface = FontName }, new A.EastAsianFont { Typeface = string.Empty }, new A.ComplexScriptFont { Typeface = string.Empty }),
        new A.MinorFont(new A.LatinFont { Typeface = FontName }, new A.EastAsianFont { Typeface = string.Empty }, new A.ComplexScriptFont { Typeface = string.Empty }))
    {
        Name = ThemeName,
    };

    private static A.FormatScheme FormatScheme() => new(
        new A.FillStyleList(Enumerable.Range(0, StyleCount).Select(_ => PlaceholderFill())),
        new A.LineStyleList(new[] { ThinLineWidthEmu, MediumLineWidthEmu, ThickLineWidthEmu }.Select(Line)),
        new A.EffectStyleList(Enumerable.Range(0, StyleCount).Select(_ => new A.EffectStyle(new A.EffectList()))),
        new A.BackgroundFillStyleList(Enumerable.Range(0, StyleCount).Select(_ => PlaceholderFill())))
    {
        Name = ThemeName,
    };

    private static A.SolidFill PlaceholderFill() => new(new A.SchemeColor { Val = A.SchemeColorValues.PhColor });

    private static A.Outline Line(int width) => new(PlaceholderFill(), new A.PresetDash { Val = A.PresetLineDashValues.Solid })
    {
        Width = width,
        CapType = A.LineCapValues.Flat,
        CompoundLineType = A.CompoundLineValues.Single,
        Alignment = A.PenAlignmentValues.Center,
    };
}

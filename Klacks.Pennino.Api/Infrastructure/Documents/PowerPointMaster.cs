// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using DocumentFormat.OpenXml;
using Klacks.Pennino.Api.Domain.Enums;
using A = DocumentFormat.OpenXml.Drawing;
using P = DocumentFormat.OpenXml.Presentation;

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// The slide master of a deck with its six layouts (title, section, title and content, two content, title only for tables, closing)
/// and the notes master. Layouts hold real placeholders with their position and text style, so the slides only fill them and the
/// owner can edit the deck or apply another design in PowerPoint. Content layouts carry the accent rule under the title and the slide
/// number; the title and closing layouts have the dark violet background, the section layout the light one with an accent bar.
/// </summary>
internal static class PowerPointMaster
{
    public static readonly SlideLayout[] Layouts =
        [SlideLayout.Title, SlideLayout.Section, SlideLayout.Bullets, SlideLayout.TwoColumn, SlideLayout.Table, SlideLayout.Closing];

    private const string MasterTitleName = "Title Placeholder 1";
    private const string MasterBodyName = "Text Placeholder 2";
    private const string SlideNumberName = "Slide Number Placeholder";
    private const string TitleName = "Title 1";
    private const string SubtitleName = "Subtitle 2";
    private const string BodyName = "Content Placeholder 2";
    private const string RightBodyName = "Content Placeholder 3";
    private const string RuleName = "Title Rule";
    private const string BarName = "Accent Bar";
    private const string SlideImageName = "Slide Image Placeholder 1";
    private const string NotesBodyName = "Notes Placeholder 2";
    private const string BulletFont = "Arial";
    private const string MainBullet = "•";
    private const string SubBullet = "–";
    private const string ClosingLayoutName = "Closing";
    private const string MajorLatin = "+mj-lt";
    private const string MinorLatin = "+mn-lt";
    private const int MainBulletMargin = 342900;
    private const int SubBulletMargin = 742950;
    private const int SubBulletIndent = 285750;
    private const int OtherFontSize = 18;
    private const int KerningHundredths = 1200;
    private const int SpacingHundredths = SlideTextFit.ParagraphSpacingPoints * PowerPointShapes.HundredthsPerPoint;
    private const uint NotesSlideImageIndex = 2;
    private const uint NotesBodyIndex = 3;

    /// <param name="layoutIds">The ids of the layouts, in the order of <see cref="Layouts"/></param>
    public static P.SlideMaster Master(IEnumerable<P.SlideLayoutId> layoutIds)
    {
        var shapes = new OpenXmlElement[]
        {
            PowerPointShapes.Placeholder(
                PowerPointIds.FirstShapeId, MasterTitleName, new P.PlaceholderShape { Type = P.PlaceholderValues.Title },
                PowerPointBoxes.ContentTitle, PowerPointShapes.Body(A.TextAnchoringTypeValues.Bottom, false, [])),
            PowerPointShapes.Placeholder(
                PowerPointIds.FirstShapeId + 1, MasterBodyName,
                new P.PlaceholderShape { Type = P.PlaceholderValues.Body, Index = PowerPointIds.BodyIndex },
                PowerPointBoxes.Body, PowerPointShapes.Body(A.TextAnchoringTypeValues.Top, true, [])),
            SlideNumberPlaceholder(PowerPointIds.FirstShapeId + 2),
        };

        return new P.SlideMaster(
            new P.CommonSlideData(Background(A.SchemeColorValues.Background1), PowerPointShapes.Tree(shapes)),
            ColorMap(),
            new P.SlideLayoutIdList(layoutIds),
            new P.TextStyles(TitleStyle(), BodyStyle(), OtherStyle()));
    }

    /// <param name="layout">The layout to build</param>
    public static P.SlideLayout Layout(SlideLayout layout) => layout switch
    {
        SlideLayout.Title => Cover(P.SlideLayoutValues.Title, null),
        SlideLayout.Closing => Cover(P.SlideLayoutValues.Custom, ClosingLayoutName),
        SlideLayout.Section => Section(),
        SlideLayout.Bullets => Content(SlideLayout.Bullets, P.SlideLayoutValues.Object),
        SlideLayout.TwoColumn => Content(SlideLayout.TwoColumn, P.SlideLayoutValues.TwoObjects),
        SlideLayout.Table => Content(SlideLayout.Table, P.SlideLayoutValues.TitleOnly),
        _ => throw new ArgumentOutOfRangeException(nameof(layout), layout, "Unknown slide layout."),
    };

    public static P.NotesMaster NotesMaster()
    {
        var shapes = new OpenXmlElement[]
        {
            PowerPointShapes.Placeholder(
                PowerPointIds.FirstShapeId, SlideImageName,
                new P.PlaceholderShape { Type = P.PlaceholderValues.SlideImage, Index = NotesSlideImageIndex },
                PowerPointBoxes.NotesSlideImage, null),
            PowerPointShapes.Placeholder(
                PowerPointIds.FirstShapeId + 1, NotesBodyName,
                new P.PlaceholderShape { Type = P.PlaceholderValues.Body, Index = NotesBodyIndex, Size = P.PlaceholderSizeValues.Quarter },
                PowerPointBoxes.NotesBody, PowerPointShapes.Body(A.TextAnchoringTypeValues.Top, false, [])),
        };

        return new P.NotesMaster(
            new P.CommonSlideData(Background(A.SchemeColorValues.Background1), PowerPointShapes.Tree(shapes)),
            ColorMap(),
            new P.NotesStyle(new A.Level1ParagraphProperties(DefaultRun(SlideTextFit.NotesFontSize, A.SchemeColorValues.Text1, MinorLatin))
            {
                LeftMargin = 0,
                Alignment = A.TextAlignmentTypeValues.Left,
            }));
    }

    /// <param name="layout">A layout</param>
    /// <returns>The layout name PowerPoint shows</returns>
    public static string NameOf(SlideLayout layout) => layout switch
    {
        SlideLayout.Title => "Title Slide",
        SlideLayout.Section => "Section Header",
        SlideLayout.Bullets => "Title and Content",
        SlideLayout.TwoColumn => "Two Content",
        SlideLayout.Table => "Title Only",
        SlideLayout.Closing => ClosingLayoutName,
        _ => throw new ArgumentOutOfRangeException(nameof(layout), layout, "Unknown slide layout."),
    };

    private static P.SlideLayout Cover(P.SlideLayoutValues type, string? name)
    {
        var shapes = new OpenXmlElement[]
        {
            LayoutPlaceholder(
                PowerPointIds.FirstShapeId, TitleName, new P.PlaceholderShape { Type = P.PlaceholderValues.CenteredTitle },
                PowerPointBoxes.CoverTitle, A.TextAnchoringTypeValues.Bottom,
                Level(SlideTextFit.CoverTitleSteps[0], A.SchemeColorValues.Background1, MajorLatin, false)),
            LayoutPlaceholder(
                PowerPointIds.FirstShapeId + 1, SubtitleName,
                new P.PlaceholderShape { Type = P.PlaceholderValues.SubTitle, Index = PowerPointIds.BodyIndex },
                PowerPointBoxes.CoverSubtitle, A.TextAnchoringTypeValues.Top,
                Level(SlideTextFit.CoverSubtitleSteps[0], A.SchemeColorValues.Background1, MinorLatin, false)),
        };

        return Wrap(type, name ?? NameOf(SlideLayout.Title), Background(A.SchemeColorValues.Text2), shapes);
    }

    private static P.SlideLayout Section()
    {
        var shapes = new OpenXmlElement[]
        {
            PowerPointShapes.Rectangle(PowerPointIds.FirstShapeId, BarName, PowerPointBoxes.SectionBar, A.SchemeColorValues.Accent1),
            LayoutPlaceholder(
                PowerPointIds.FirstShapeId + 1, TitleName, new P.PlaceholderShape { Type = P.PlaceholderValues.Title },
                PowerPointBoxes.SectionTitle, A.TextAnchoringTypeValues.Bottom,
                Level(SlideTextFit.SectionTitleSteps[0], A.SchemeColorValues.Text2, MajorLatin, false)),
            LayoutPlaceholder(
                PowerPointIds.FirstShapeId + 2, SubtitleName,
                new P.PlaceholderShape { Type = P.PlaceholderValues.Body, Index = PowerPointIds.BodyIndex },
                PowerPointBoxes.SectionSubtitle, A.TextAnchoringTypeValues.Top,
                Level(SlideTextFit.SectionSubtitleSteps[0], A.SchemeColorValues.Text1, MinorLatin, false)),
        };

        return Wrap(P.SlideLayoutValues.SectionHeader, NameOf(SlideLayout.Section), Background(A.SchemeColorValues.Background2), shapes);
    }

    private static P.SlideLayout Content(SlideLayout layout, P.SlideLayoutValues type)
    {
        var id = PowerPointIds.FirstShapeId;
        var shapes = new List<OpenXmlElement>
        {
            LayoutPlaceholder(
                id++, TitleName, new P.PlaceholderShape { Type = P.PlaceholderValues.Title },
                PowerPointBoxes.ContentTitle, A.TextAnchoringTypeValues.Bottom,
                Level(SlideTextFit.TitleSteps[0], A.SchemeColorValues.Text1, MajorLatin, false)),
            PowerPointShapes.Rectangle(id++, RuleName, PowerPointBoxes.Rule, A.SchemeColorValues.Accent1),
        };

        if (layout == SlideLayout.Bullets)
        {
            shapes.Add(PowerPointShapes.Placeholder(
                id++, BodyName, new P.PlaceholderShape { Index = PowerPointIds.BodyIndex },
                PowerPointBoxes.Body, PowerPointShapes.Body(A.TextAnchoringTypeValues.Top, true, [])));
        }
        else if (layout == SlideLayout.TwoColumn)
        {
            shapes.Add(PowerPointShapes.Placeholder(
                id++, BodyName, new P.PlaceholderShape { Size = P.PlaceholderSizeValues.Half, Index = PowerPointIds.BodyIndex },
                PowerPointBoxes.LeftColumn, PowerPointShapes.Body(A.TextAnchoringTypeValues.Top, true, [])));
            shapes.Add(PowerPointShapes.Placeholder(
                id++, RightBodyName, new P.PlaceholderShape { Size = P.PlaceholderSizeValues.Half, Index = PowerPointIds.RightColumnIndex },
                PowerPointBoxes.RightColumn, PowerPointShapes.Body(A.TextAnchoringTypeValues.Top, true, [])));
        }

        shapes.Add(SlideNumberPlaceholder(id));
        return Wrap(type, NameOf(layout), null, shapes);
    }

    private static P.SlideLayout Wrap(P.SlideLayoutValues type, string name, P.Background? background, IEnumerable<OpenXmlElement> shapes)
    {
        var data = background is null
            ? new P.CommonSlideData(PowerPointShapes.Tree(shapes)) { Name = name }
            : new P.CommonSlideData(background, PowerPointShapes.Tree(shapes)) { Name = name };
        return new P.SlideLayout(data, new P.ColorMapOverride(new A.MasterColorMapping())) { Type = type, Preserve = true };
    }

    private static P.Shape SlideNumberPlaceholder(uint id) => PowerPointShapes.Placeholder(
        id, SlideNumberName,
        new P.PlaceholderShape { Type = P.PlaceholderValues.SlideNumber, Size = P.PlaceholderSizeValues.Quarter, Index = PowerPointIds.SlideNumberIndex },
        PowerPointBoxes.SlideNumber,
        new P.TextBody(
            new A.BodyProperties { Anchor = A.TextAnchoringTypeValues.Center },
            new A.ListStyle(new A.Level1ParagraphProperties(DefaultRun(SlideTextFit.SlideNumberFontSize, null, MinorLatin, PowerPointTheme.MutedText))
            {
                Alignment = A.TextAlignmentTypeValues.Right,
            }),
            new A.Paragraph(new A.EndParagraphRunProperties())));

    private static P.Shape LayoutPlaceholder(
        uint id, string name, P.PlaceholderShape placeholder, SlideBox box, A.TextAnchoringTypeValues anchor, A.Level1ParagraphProperties level) =>
        PowerPointShapes.Placeholder(
            id, name, placeholder, box,
            new P.TextBody(new A.BodyProperties { Anchor = anchor }, new A.ListStyle(level), new A.Paragraph(new A.EndParagraphRunProperties())));

    private static A.Level1ParagraphProperties Level(int size, A.SchemeColorValues color, string font, bool bullet)
    {
        var level = new A.Level1ParagraphProperties { LeftMargin = 0, Indent = 0, Alignment = A.TextAlignmentTypeValues.Left };
        if (!bullet)
        {
            level.Append(new A.NoBullet());
        }

        level.Append(DefaultRun(size, color, font));
        return level;
    }

    private static P.Background Background(A.SchemeColorValues color) =>
        new(new P.BackgroundProperties(new A.SolidFill(new A.SchemeColor { Val = color }), new A.EffectList()));

    private static P.ColorMap ColorMap() => new()
    {
        Background1 = A.ColorSchemeIndexValues.Light1,
        Text1 = A.ColorSchemeIndexValues.Dark1,
        Background2 = A.ColorSchemeIndexValues.Light2,
        Text2 = A.ColorSchemeIndexValues.Dark2,
        Accent1 = A.ColorSchemeIndexValues.Accent1,
        Accent2 = A.ColorSchemeIndexValues.Accent2,
        Accent3 = A.ColorSchemeIndexValues.Accent3,
        Accent4 = A.ColorSchemeIndexValues.Accent4,
        Accent5 = A.ColorSchemeIndexValues.Accent5,
        Accent6 = A.ColorSchemeIndexValues.Accent6,
        Hyperlink = A.ColorSchemeIndexValues.Hyperlink,
        FollowedHyperlink = A.ColorSchemeIndexValues.FollowedHyperlink,
    };

    private static P.TitleStyle TitleStyle() => new(
        new A.Level1ParagraphProperties(DefaultRun(SlideTextFit.TitleSteps[0], A.SchemeColorValues.Text1, MajorLatin))
        {
            Alignment = A.TextAlignmentTypeValues.Left,
        });

    private static P.BodyStyle BodyStyle() => new(
        BulletLevel(new A.Level1ParagraphProperties { LeftMargin = MainBulletMargin, Indent = -MainBulletMargin }, MainBullet, SlideTextFit.BulletSteps[0]),
        BulletLevel(
            new A.Level2ParagraphProperties { LeftMargin = SubBulletMargin, Indent = -SubBulletIndent },
            SubBullet,
            SlideTextFit.BulletSteps[0] - SlideTextFit.SubLevelReductionPoints));

    private static P.OtherStyle OtherStyle() => new(
        new A.Level1ParagraphProperties(DefaultRun(OtherFontSize, A.SchemeColorValues.Text1, MinorLatin)) { Alignment = A.TextAlignmentTypeValues.Left });

    private static T BulletLevel<T>(T level, string bullet, int size) where T : A.TextParagraphPropertiesType
    {
        level.Alignment = A.TextAlignmentTypeValues.Left;
        level.Append(
            new A.SpaceBefore(new A.SpacingPoints { Val = SpacingHundredths }),
            new A.BulletColor(new A.SchemeColor { Val = A.SchemeColorValues.Accent1 }),
            new A.BulletFont { Typeface = BulletFont },
            new A.CharacterBullet { Char = bullet },
            DefaultRun(size, A.SchemeColorValues.Text1, MinorLatin));
        return level;
    }

    private static A.DefaultRunProperties DefaultRun(int size, A.SchemeColorValues? color, string font, string? hex = null)
    {
        var run = new A.DefaultRunProperties { FontSize = size * PowerPointShapes.HundredthsPerPoint, Kerning = KerningHundredths };
        if (hex is not null)
        {
            run.Append(new A.SolidFill(new A.RgbColorModelHex { Val = hex }));
        }
        else if (color is { } scheme)
        {
            run.Append(new A.SolidFill(new A.SchemeColor { Val = scheme }));
        }

        run.Append(new A.LatinFont { Typeface = font });
        return run;
    }
}

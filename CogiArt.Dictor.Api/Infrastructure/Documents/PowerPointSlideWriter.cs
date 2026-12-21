// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using DocumentFormat.OpenXml;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Enums;
using A = DocumentFormat.OpenXml.Drawing;
using P = DocumentFormat.OpenXml.Presentation;

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// Writes one slide from a checked <see cref="SlidePlan"/>: only placeholder shapes that take position and style from their layout,
/// plus the table frame of a table slide. Every text box gets the largest font step of its layout that <see cref="SlideTextFit"/>
/// estimates to fit; body boxes also allow PowerPoint to shrink text the owner adds later. Content slides show the slide number.
/// </summary>
internal static class PowerPointSlideWriter
{
    private const string TitleName = "Title 1";
    private const string SubtitleName = "Subtitle 2";
    private const string BodyName = "Content Placeholder 2";
    private const string RightBodyName = "Content Placeholder 3";
    private const string SlideNumberName = "Slide Number Placeholder";
    private const double MainBulletMarginPoints = 27;
    private const double SubBulletMarginPoints = 58.5;

    /// <param name="slide">The checked slide</param>
    /// <param name="language">The language tag of the text (for example de-CH)</param>
    public static P.Slide Build(SlidePlan slide, string language)
    {
        var shapes = slide.Layout switch
        {
            SlideLayout.Title or SlideLayout.Closing => Cover(slide, language),
            SlideLayout.Section => Section(slide, language),
            SlideLayout.Bullets => Bullets(slide, language),
            SlideLayout.TwoColumn => TwoColumns(slide, language),
            SlideLayout.Table => Table(slide, language),
            _ => throw new ArgumentOutOfRangeException(nameof(slide), slide.Layout, "Unknown slide layout."),
        };

        return new P.Slide(
            new P.CommonSlideData(PowerPointShapes.Tree(shapes)),
            new P.ColorMapOverride(new A.MasterColorMapping()));
    }

    /// <param name="box">A text box</param>
    /// <returns>The width text may use, without the side insets</returns>
    public static double TextWidth(SlideBox box) => box.WidthPoints - (2 * PowerPointBoxes.SideInset / SlideBox.EmuPerPoint);

    /// <param name="box">A text box</param>
    /// <returns>The height text may use, without the top and bottom insets</returns>
    public static double TextHeight(SlideBox box) => box.HeightPoints - (2 * PowerPointBoxes.TopBottomInset / SlideBox.EmuPerPoint);

    /// <param name="text">A one-paragraph text</param>
    /// <param name="box">Its box</param>
    /// <param name="steps">The font steps of the box</param>
    public static int FitSingle(string text, SlideBox box, IReadOnlyList<int> steps) => SlideTextFit.Choose(
        steps, size => SlideTextFit.Height(SlideTextFit.Lines(text, TextWidth(box), size), size) <= TextHeight(box));

    /// <param name="bullets">The bullets of a box</param>
    /// <param name="heading">An optional heading paragraph above them</param>
    /// <param name="box">The box</param>
    /// <param name="steps">The font steps of the box</param>
    public static int FitBullets(IReadOnlyList<SlideBullet> bullets, string? heading, SlideBox box, IReadOnlyList<int> steps) =>
        SlideTextFit.Choose(steps, size =>
        {
            var width = TextWidth(box);
            var height = heading is null ? 0 : SlideTextFit.Height(SlideTextFit.Lines(heading, width, size), size) + SlideTextFit.ParagraphSpacingPoints;
            foreach (var bullet in bullets)
            {
                var bulletSize = SizeOf(bullet, size);
                var margin = bullet.Level == 0 ? MainBulletMarginPoints : SubBulletMarginPoints;
                height += SlideTextFit.Height(SlideTextFit.Lines(bullet.Text, width - margin, bulletSize), bulletSize)
                    + SlideTextFit.ParagraphSpacingPoints;
            }

            return height <= TextHeight(box);
        });

    /// <param name="bullet">A bullet</param>
    /// <param name="size">The font size of the box</param>
    public static int SizeOf(SlideBullet bullet, int size) => bullet.Level == 0 ? size : size - SlideTextFit.SubLevelReductionPoints;

    private static IEnumerable<OpenXmlElement> Cover(SlidePlan slide, string language)
    {
        var titleSize = FitSingle(slide.Title, PowerPointBoxes.CoverTitle, SlideTextFit.CoverTitleSteps);
        yield return PowerPointShapes.Placeholder(
            PowerPointIds.FirstShapeId, TitleName, new P.PlaceholderShape { Type = P.PlaceholderValues.CenteredTitle }, null,
            PowerPointShapes.Body(null, false, [PowerPointShapes.Paragraph(slide.Title, language, titleSize)]));
        if (slide.Subtitle is { Length: > 0 } subtitle)
        {
            var size = FitSingle(subtitle, PowerPointBoxes.CoverSubtitle, SlideTextFit.CoverSubtitleSteps);
            yield return PowerPointShapes.Placeholder(
                PowerPointIds.FirstShapeId + 1, SubtitleName,
                new P.PlaceholderShape { Type = P.PlaceholderValues.SubTitle, Index = PowerPointIds.BodyIndex }, null,
                PowerPointShapes.Body(null, false, [PowerPointShapes.Paragraph(subtitle, language, size)]));
        }
    }

    private static IEnumerable<OpenXmlElement> Section(SlidePlan slide, string language)
    {
        var titleSize = FitSingle(slide.Title, PowerPointBoxes.SectionTitle, SlideTextFit.SectionTitleSteps);
        yield return PowerPointShapes.Placeholder(
            PowerPointIds.FirstShapeId, TitleName, new P.PlaceholderShape { Type = P.PlaceholderValues.Title }, null,
            PowerPointShapes.Body(null, false, [PowerPointShapes.Paragraph(slide.Title, language, titleSize)]));
        if (slide.Subtitle is { Length: > 0 } subtitle)
        {
            var size = FitSingle(subtitle, PowerPointBoxes.SectionSubtitle, SlideTextFit.SectionSubtitleSteps);
            yield return PowerPointShapes.Placeholder(
                PowerPointIds.FirstShapeId + 1, SubtitleName,
                new P.PlaceholderShape { Type = P.PlaceholderValues.Body, Index = PowerPointIds.BodyIndex }, null,
                PowerPointShapes.Body(null, false, [PowerPointShapes.Paragraph(subtitle, language, size)]));
        }
    }

    private static IEnumerable<OpenXmlElement> Bullets(SlidePlan slide, string language)
    {
        var id = PowerPointIds.FirstShapeId;
        yield return ContentTitle(slide, language, id++);
        var bullets = slide.Bullets ?? [];
        var size = FitBullets(bullets, null, PowerPointBoxes.Body, SlideTextFit.BulletSteps);
        yield return PowerPointShapes.Placeholder(
            id++, BodyName, new P.PlaceholderShape { Index = PowerPointIds.BodyIndex }, null,
            PowerPointShapes.Body(null, true, bullets.Select(bullet => BulletParagraph(bullet, language, size))));
        yield return SlideNumber(language, id);
    }

    private static IEnumerable<OpenXmlElement> TwoColumns(SlidePlan slide, string language)
    {
        var id = PowerPointIds.FirstShapeId;
        yield return ContentTitle(slide, language, id++);
        var left = slide.Left ?? new SlideColumn(null, []);
        var right = slide.Right ?? new SlideColumn(null, []);
        var size = Math.Min(
            FitBullets(left.Bullets, left.Heading, PowerPointBoxes.LeftColumn, SlideTextFit.ColumnSteps),
            FitBullets(right.Bullets, right.Heading, PowerPointBoxes.RightColumn, SlideTextFit.ColumnSteps));
        yield return Column(left, id++, BodyName, PowerPointIds.BodyIndex, language, size);
        yield return Column(right, id++, RightBodyName, PowerPointIds.RightColumnIndex, language, size);
        yield return SlideNumber(language, id);
    }

    private static IEnumerable<OpenXmlElement> Table(SlidePlan slide, string language)
    {
        var id = PowerPointIds.FirstShapeId;
        yield return ContentTitle(slide, language, id++);
        yield return PowerPointTableWriter.Build(slide.Columns ?? [], slide.Rows ?? [], language, id++);
        yield return SlideNumber(language, id);
    }

    private static P.Shape ContentTitle(SlidePlan slide, string language, uint id)
    {
        var size = FitSingle(slide.Title, PowerPointBoxes.ContentTitle, SlideTextFit.TitleSteps);
        return PowerPointShapes.Placeholder(
            id, TitleName, new P.PlaceholderShape { Type = P.PlaceholderValues.Title }, null,
            PowerPointShapes.Body(null, false, [PowerPointShapes.Paragraph(slide.Title, language, size)]));
    }

    private static P.Shape Column(SlideColumn column, uint id, string name, uint index, string language, int size)
    {
        var paragraphs = new List<A.Paragraph>();
        if (column.Heading is { Length: > 0 } heading)
        {
            paragraphs.Add(PowerPointShapes.Paragraph(
                heading, language, size, bold: true,
                properties: new A.ParagraphProperties(new A.NoBullet()) { LeftMargin = 0, Indent = 0 }));
        }

        paragraphs.AddRange(column.Bullets.Select(bullet => BulletParagraph(bullet, language, size)));
        return PowerPointShapes.Placeholder(
            id, name, new P.PlaceholderShape { Size = P.PlaceholderSizeValues.Half, Index = index }, null,
            PowerPointShapes.Body(null, true, paragraphs));
    }

    private static A.Paragraph BulletParagraph(SlideBullet bullet, string language, int size) => PowerPointShapes.Paragraph(
        bullet.Text,
        language,
        SizeOf(bullet, size),
        properties: bullet.Level == 0 ? null : new A.ParagraphProperties { Level = bullet.Level });

    private static P.Shape SlideNumber(string language, uint id) => PowerPointShapes.Placeholder(
        id, SlideNumberName,
        new P.PlaceholderShape { Type = P.PlaceholderValues.SlideNumber, Size = P.PlaceholderSizeValues.Quarter, Index = PowerPointIds.SlideNumberIndex },
        null,
        new P.TextBody(
            new A.BodyProperties(),
            new A.ListStyle(),
            PowerPointShapes.SlideNumber(language, SlideTextFit.SlideNumberFontSize, PowerPointTheme.MutedText)));
}

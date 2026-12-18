// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using DocumentFormat.OpenXml;
using A = DocumentFormat.OpenXml.Drawing;
using P = DocumentFormat.OpenXml.Presentation;

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// Builds the shapes of masters, layouts, slides and notes: the root of a shape tree, placeholders (with or without a position of
/// their own), a filled rectangle without text, and paragraphs whose text is only ever written as plain runs. A text never becomes a
/// field, a link or an action; it passes <see cref="XmlTextSanitizer"/> first.
/// </summary>
internal static class PowerPointShapes
{
    public const int HundredthsPerPoint = 100;

    /// <param name="shapes">The shapes of the tree, in drawing order</param>
    public static P.ShapeTree Tree(IEnumerable<OpenXmlElement> shapes)
    {
        var tree = new P.ShapeTree(
            new P.NonVisualGroupShapeProperties(
                new P.NonVisualDrawingProperties { Id = PowerPointIds.GroupShapeId, Name = string.Empty },
                new P.NonVisualGroupShapeDrawingProperties(),
                new P.ApplicationNonVisualDrawingProperties()),
            new P.GroupShapeProperties(new A.TransformGroup(
                new A.Offset { X = 0, Y = 0 },
                new A.Extents { Cx = 0, Cy = 0 },
                new A.ChildOffset { X = 0, Y = 0 },
                new A.ChildExtents { Cx = 0, Cy = 0 })));
        tree.Append(shapes);
        return tree;
    }

    /// <param name="id">The shape id, unique in its tree</param>
    /// <param name="name">The shape name</param>
    /// <param name="placeholder">The placeholder the shape fills or defines</param>
    /// <param name="box">The position; null inherits it from the layout</param>
    /// <param name="body">The text body; null for a placeholder without text (slide image of a notes page)</param>
    public static P.Shape Placeholder(uint id, string name, P.PlaceholderShape placeholder, SlideBox? box, P.TextBody? body)
    {
        var shape = new P.Shape(
            new P.NonVisualShapeProperties(
                new P.NonVisualDrawingProperties { Id = id, Name = name },
                new P.NonVisualShapeDrawingProperties(new A.ShapeLocks { NoGrouping = true }),
                new P.ApplicationNonVisualDrawingProperties(placeholder)),
            box is { } position ? new P.ShapeProperties(Transform(position)) : new P.ShapeProperties());
        if (body is not null)
        {
            shape.Append(body);
        }

        return shape;
    }

    /// <param name="id">The shape id, unique in its tree</param>
    /// <param name="name">The shape name</param>
    /// <param name="box">The position</param>
    /// <param name="color">The fill colour of the theme</param>
    public static P.Shape Rectangle(uint id, string name, SlideBox box, A.SchemeColorValues color) => new(
        new P.NonVisualShapeProperties(
            new P.NonVisualDrawingProperties { Id = id, Name = name },
            new P.NonVisualShapeDrawingProperties(),
            new P.ApplicationNonVisualDrawingProperties()),
        new P.ShapeProperties(
            Transform(box),
            new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle },
            new A.SolidFill(new A.SchemeColor { Val = color }),
            new A.Outline(new A.NoFill())));

    /// <param name="box">A position</param>
    public static A.Transform2D Transform(SlideBox box) => new(
        new A.Offset { X = box.X, Y = box.Y },
        new A.Extents { Cx = box.Width, Cy = box.Height });

    /// <param name="anchor">The vertical anchor of the text</param>
    /// <param name="autofit">True for a body that PowerPoint may shrink when the owner adds text later</param>
    /// <param name="paragraphs">The paragraphs, at least one</param>
    public static P.TextBody Body(A.TextAnchoringTypeValues? anchor, bool autofit, IEnumerable<A.Paragraph> paragraphs)
    {
        var properties = new A.BodyProperties();
        if (anchor is { } value)
        {
            properties.Anchor = value;
        }

        if (autofit)
        {
            properties.Append(new A.NormalAutoFit());
        }

        var body = new P.TextBody(properties, new A.ListStyle());
        var list = paragraphs.ToList();
        body.Append(list.Count == 0 ? [Empty()] : list);
        return body;
    }

    /// <param name="text">The plain text of the paragraph</param>
    /// <param name="language">The language tag of the run (for example de-CH)</param>
    /// <param name="sizePoints">The font size</param>
    /// <param name="bold">True for bold</param>
    /// <param name="properties">Paragraph properties (level, bullet), or null</param>
    /// <param name="color">A fixed text colour (hex), or null to inherit</param>
    public static A.Paragraph Paragraph(
        string text, string language, int sizePoints, bool bold = false, A.ParagraphProperties? properties = null, string? color = null)
    {
        var paragraph = new A.Paragraph();
        if (properties is not null)
        {
            paragraph.Append(properties);
        }

        var runProperties = RunProperties(language, sizePoints, bold, color);
        var clean = XmlTextSanitizer.Clean(text);
        if (clean.Length > 0)
        {
            paragraph.Append(new A.Run(runProperties, new A.Text(clean)));
        }

        paragraph.Append(EndProperties(language, sizePoints));
        return paragraph;
    }

    /// <returns>A paragraph without text</returns>
    public static A.Paragraph Empty() => new(new A.EndParagraphRunProperties());

    /// <param name="language">The language tag of the field</param>
    /// <param name="sizePoints">The font size</param>
    /// <param name="color">The text colour (hex)</param>
    public static A.Paragraph SlideNumber(string language, int sizePoints, string color) => new(
        new A.ParagraphProperties { Alignment = A.TextAlignmentTypeValues.Right },
        new A.Field(RunProperties(language, sizePoints, false, color), new A.Text(PowerPointIds.SlideNumberPlaceholderText))
        {
            Id = PowerPointIds.SlideNumberFieldId,
            Type = PowerPointIds.SlideNumberFieldType,
        },
        EndProperties(language, sizePoints));

    private static A.RunProperties RunProperties(string language, int sizePoints, bool bold, string? color)
    {
        var properties = new A.RunProperties { Language = language, FontSize = sizePoints * HundredthsPerPoint, Dirty = false };
        if (bold)
        {
            properties.Bold = true;
        }

        if (color is not null)
        {
            properties.Append(new A.SolidFill(new A.RgbColorModelHex { Val = color }));
        }

        return properties;
    }

    private static A.EndParagraphRunProperties EndProperties(string language, int sizePoints) =>
        new() { Language = language, FontSize = sizePoints * HundredthsPerPoint, Dirty = false };
}

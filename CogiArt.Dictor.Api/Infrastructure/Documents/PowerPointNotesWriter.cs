// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using DocumentFormat.OpenXml;
using A = DocumentFormat.OpenXml.Drawing;
using P = DocumentFormat.OpenXml.Presentation;

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// Writes the notes page of a slide: the slide image placeholder and the notes body with one plain paragraph per line of the notes.
/// </summary>
internal static class PowerPointNotesWriter
{
    private const string SlideImageName = "Slide Image Placeholder 1";
    private const string NotesName = "Notes Placeholder 2";
    private const char LineFeed = '\n';

    /// <param name="notes">The speaker notes, lines separated by a line feed</param>
    /// <param name="language">The language tag of the text</param>
    public static P.NotesSlide Build(string notes, string language)
    {
        var shapes = new OpenXmlElement[]
        {
            new P.Shape(
                new P.NonVisualShapeProperties(
                    new P.NonVisualDrawingProperties { Id = PowerPointIds.FirstShapeId, Name = SlideImageName },
                    new P.NonVisualShapeDrawingProperties(new A.ShapeLocks { NoGrouping = true, NoRotation = true, NoChangeAspect = true }),
                    new P.ApplicationNonVisualDrawingProperties(new P.PlaceholderShape { Type = P.PlaceholderValues.SlideImage })),
                new P.ShapeProperties()),
            PowerPointShapes.Placeholder(
                PowerPointIds.FirstShapeId + 1, NotesName,
                new P.PlaceholderShape { Type = P.PlaceholderValues.Body, Index = PowerPointIds.BodyIndex },
                null,
                PowerPointShapes.Body(
                    null,
                    false,
                    notes.Split(LineFeed).Select(line => PowerPointShapes.Paragraph(line, language, SlideTextFit.NotesFontSize)))),
        };

        return new P.NotesSlide(new P.CommonSlideData(PowerPointShapes.Tree(shapes)), new P.ColorMapOverride(new A.MasterColorMapping()));
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using DocumentFormat.OpenXml.Packaging;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Enums;
using A = DocumentFormat.OpenXml.Drawing;
using P = DocumentFormat.OpenXml.Presentation;

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// Builds a PowerPoint deck in code from checked slides (no template file): a 16:9 presentation with the theme "Pennino", one slide
/// master with six layouts whose placeholders the slides fill, a notes master and a notes page for every slide with speaker notes,
/// empty presentation, view and table style properties, and core properties with the title only. The package has no hyperlinks,
/// actions, external relationships, media, embedded objects or macros; text is only ever plain runs. Part ids, slide and layout ids,
/// zip entries and core property timestamps are fixed, so the same slides at the same clock time give the same bytes. Every result
/// passes <see cref="OpenXmlValidationGate.EnsureValidPresentation"/>.
/// </summary>
/// <param name="time">Supplies the UTC time of the core properties</param>
/// <param name="validationGate">Rejects a deck with Open XML validation errors</param>
public sealed class PowerPointDeckRenderer(TimeProvider time, OpenXmlValidationGate validationGate) : IDeckRenderer
{
    public const string PresentationContentType = "application/vnd.openxmlformats-officedocument.presentationml.presentation.main+xml";

    private const string CorePropertiesContentType = "application/vnd.openxmlformats-package.core-properties+xml";
    private const string MinorLatin = "+mn-lt";
    private const int DefaultFontSize = 18;

    /// <param name="title">The deck title (core properties)</param>
    /// <param name="slides">The checked slides, at least one</param>
    /// <param name="language">The document language (language tag of the text)</param>
    /// <returns>The bytes of a valid .pptx file</returns>
    public byte[] Render(string title, IReadOnlyList<SlidePlan> slides, string language)
    {
        var languageTag = DocumentLanguageFormats.For(language).CultureName;
        using var stream = new MemoryStream();
        using (var document = PresentationDocument.Create(stream, DocumentFormat.OpenXml.PresentationDocumentType.Presentation))
        {
            var presentationPart = document.AddNewPart<PresentationPart>(PresentationContentType, PowerPointIds.PresentationPart);
            var masterPart = presentationPart.AddNewPart<SlideMasterPart>(PowerPointIds.MasterPart);
            var themePart = masterPart.AddNewPart<ThemePart>(PowerPointIds.ThemePart);
            themePart.Theme = PowerPointTheme.Build();
            presentationPart.AddPart(themePart, PowerPointIds.ThemePart);
            var layoutParts = AddLayouts(masterPart);

            NotesMasterPart? notesMasterPart = null;
            if (slides.Any(slide => !string.IsNullOrEmpty(slide.Notes)))
            {
                notesMasterPart = presentationPart.AddNewPart<NotesMasterPart>(PowerPointIds.NotesMasterPart);
                notesMasterPart.AddNewPart<ThemePart>(PowerPointIds.NotesThemePart).Theme = PowerPointTheme.Build();
                notesMasterPart.NotesMaster = PowerPointMaster.NotesMaster();
            }

            var slideIds = new P.SlideIdList();
            for (var index = 0; index < slides.Count; index++)
            {
                var slide = slides[index];
                var relationshipId = PowerPointIds.SlidePartPrefix + (index + 1).ToString(CultureInfo.InvariantCulture);
                var slidePart = presentationPart.AddNewPart<SlidePart>(relationshipId);
                slidePart.Slide = PowerPointSlideWriter.Build(slide, languageTag);
                slidePart.AddPart(layoutParts[slide.Layout], PowerPointIds.SlideLayoutOfSlide);
                if (notesMasterPart is not null && !string.IsNullOrEmpty(slide.Notes))
                {
                    var notesPart = slidePart.AddNewPart<NotesSlidePart>(PowerPointIds.NotesOfSlide);
                    notesPart.NotesSlide = PowerPointNotesWriter.Build(slide.Notes, languageTag);
                    notesPart.AddPart(notesMasterPart, PowerPointIds.NotesMasterOfNotes);
                    notesPart.AddPart(slidePart, PowerPointIds.SlideOfNotes);
                }

                slideIds.Append(new P.SlideId { Id = PowerPointIds.FirstSlideId + (uint)index, RelationshipId = relationshipId });
            }

            presentationPart.AddNewPart<PresentationPropertiesPart>(PowerPointIds.PresentationPropertiesPart).PresentationProperties =
                new P.PresentationProperties();
            presentationPart.AddNewPart<ViewPropertiesPart>(PowerPointIds.ViewPropertiesPart).ViewProperties = new P.ViewProperties();
            presentationPart.AddNewPart<TableStylesPart>(PowerPointIds.TableStylesPart).TableStyleList =
                new A.TableStyleList { Default = PowerPointIds.DefaultTableStyleId };
            presentationPart.Presentation = Presentation(slideIds, notesMasterPart is not null);

            var core = document.AddNewPart<CoreFilePropertiesPart>(CorePropertiesContentType, PowerPointIds.CorePropertiesPart);
            using var coreStream = new MemoryStream(CorePropertiesXml.Write(title, time.GetUtcNow()));
            core.FeedData(coreStream);
        }

        var bytes = DeterministicZip.Normalize(stream.ToArray());
        validationGate.EnsureValidPresentation(bytes);
        return bytes;
    }

    private static Dictionary<SlideLayout, SlideLayoutPart> AddLayouts(SlideMasterPart masterPart)
    {
        var parts = new Dictionary<SlideLayout, SlideLayoutPart>();
        var layoutIds = new List<P.SlideLayoutId>();
        for (var index = 0; index < PowerPointMaster.Layouts.Length; index++)
        {
            var layout = PowerPointMaster.Layouts[index];
            var relationshipId = PowerPointIds.LayoutPartPrefix + (index + 1).ToString(CultureInfo.InvariantCulture);
            var part = masterPart.AddNewPart<SlideLayoutPart>(relationshipId);
            part.SlideLayout = PowerPointMaster.Layout(layout);
            part.AddPart(masterPart, PowerPointIds.MasterOfLayout);
            parts[layout] = part;
            layoutIds.Add(new P.SlideLayoutId { Id = PowerPointIds.MasterId + 1 + (uint)index, RelationshipId = relationshipId });
        }

        masterPart.SlideMaster = PowerPointMaster.Master(layoutIds);
        return parts;
    }

    private static P.Presentation Presentation(P.SlideIdList slideIds, bool hasNotes)
    {
        var presentation = new P.Presentation(
            new P.SlideMasterIdList(new P.SlideMasterId { Id = PowerPointIds.MasterId, RelationshipId = PowerPointIds.MasterPart }))
        {
            SaveSubsetFonts = true,
        };
        if (hasNotes)
        {
            presentation.Append(new P.NotesMasterIdList(new P.NotesMasterId { Id = PowerPointIds.NotesMasterPart }));
        }

        presentation.Append(
            slideIds,
            new P.SlideSize { Cx = (int)PowerPointBoxes.SlideWidth, Cy = (int)PowerPointBoxes.SlideHeight },
            new P.NotesSize { Cx = PowerPointBoxes.NotesWidth, Cy = PowerPointBoxes.NotesHeight },
            new P.DefaultTextStyle(new A.Level1ParagraphProperties(
                new A.DefaultRunProperties(new A.LatinFont { Typeface = MinorLatin }) { FontSize = DefaultFontSize * PowerPointShapes.HundredthsPerPoint })));
        return presentation;
    }
}

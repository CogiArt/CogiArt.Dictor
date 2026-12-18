// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// The fixed ids of a deck: relationship ids of every part, the id ranges of slides (from 256) and of the master and its layouts
/// (from 2 147 483 648, unique across both), the placeholder indexes the slides share with their layouts, and the id of the one
/// field (the slide number). Fixed ids make the same deck give the same bytes.
/// </summary>
internal static class PowerPointIds
{
    public const string PresentationPart = "rIdPresentation";
    public const string CorePropertiesPart = "rIdCore";
    public const string MasterPart = "rIdMaster";
    public const string ThemePart = "rIdTheme";
    public const string NotesMasterPart = "rIdNotesMaster";
    public const string NotesThemePart = "rIdNotesTheme";
    public const string PresentationPropertiesPart = "rIdPresProps";
    public const string ViewPropertiesPart = "rIdViewProps";
    public const string TableStylesPart = "rIdTableStyles";
    public const string LayoutPartPrefix = "rIdLayout";
    public const string SlidePartPrefix = "rIdSlide";
    public const string SlideLayoutOfSlide = "rIdLayout";
    public const string MasterOfLayout = "rIdMaster";
    public const string NotesOfSlide = "rIdNotes";
    public const string NotesMasterOfNotes = "rIdNotesMaster";
    public const string SlideOfNotes = "rIdSlide";
    public const string SlideNumberFieldId = "{6F1B6B0E-3C4E-4B8B-9C55-1D0B2E7A5C01}";
    public const string SlideNumberFieldType = "slidenum";
    public const string SlideNumberPlaceholderText = "‹#›";
    public const string DefaultTableStyleId = "{5C22544A-7EE6-4342-B048-85BDC9FD1C3A}";

    public const uint FirstSlideId = 256;
    public const uint MasterId = 2147483648;
    public const uint GroupShapeId = 1;
    public const uint FirstShapeId = 2;
    public const uint BodyIndex = 1;
    public const uint RightColumnIndex = 2;
    public const uint SlideNumberIndex = 12;
}

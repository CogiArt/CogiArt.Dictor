// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// The geometry of the 16:9 deck (12 192 000 × 6 858 000 EMU) and of its portrait notes pages: where the layouts put titles, bodies,
/// columns, tables, the rule under content titles, the accent bar of a section slide and the slide number. The text insets are the
/// PowerPoint defaults, used by <see cref="SlideTextFit"/>.
/// </summary>
internal static class PowerPointBoxes
{
    public const long SlideWidth = 12192000;
    public const long SlideHeight = 6858000;
    public const long NotesWidth = 6858000;
    public const long NotesHeight = 9144000;
    public const long SideInset = 91440;
    public const long TopBottomInset = 45720;
    public const long RuleHeight = 50800;

    private const long MarginX = 609600;
    private const long ContentWidth = SlideWidth - (2 * MarginX);
    private const long ColumnGap = 457200;
    private const long ColumnWidth = (ContentWidth - ColumnGap) / 2;
    private const long BodyTop = 1645920;
    private const long BodyBottom = 6172200;
    private const long SectionIndent = 914400;
    private const long SectionWidth = SlideWidth - SectionIndent - MarginX;

    public static readonly SlideBox ContentTitle = new(MarginX, 274320, ContentWidth, 1188720);
    public static readonly SlideBox Rule = new(MarginX, 1508760, ContentWidth, RuleHeight);
    public static readonly SlideBox Body = new(MarginX, BodyTop, ContentWidth, BodyBottom - BodyTop);
    public static readonly SlideBox LeftColumn = new(MarginX, BodyTop, ColumnWidth, BodyBottom - BodyTop);
    public static readonly SlideBox RightColumn = new(MarginX + ColumnWidth + ColumnGap, BodyTop, ColumnWidth, BodyBottom - BodyTop);
    public static readonly SlideBox SlideNumber = new(10363200, 6263640, 1219200, 457200);
    public static readonly SlideBox CoverTitle = new(MarginX, 1371600, ContentWidth, 2286000);
    public static readonly SlideBox CoverSubtitle = new(MarginX, 3840480, ContentWidth, 1371600);
    public static readonly SlideBox SectionBar = new(0, 0, 228600, SlideHeight);
    public static readonly SlideBox SectionTitle = new(SectionIndent, 2286000, SectionWidth, 2011680);
    public static readonly SlideBox SectionSubtitle = new(SectionIndent, 4389120, SectionWidth, 1097280);
    public static readonly SlideBox NotesSlideImage = new(381000, 685800, 6096000, 3429000);
    public static readonly SlideBox NotesBody = new(685800, 4400550, 5486400, 3600450);
}

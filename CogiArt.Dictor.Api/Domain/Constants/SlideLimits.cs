// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Domain.Constants;

/// <summary>
/// Limits of a PowerPoint draft: slides per deck (counted after a title slide the server puts in front), the length of titles,
/// subtitles, bullets, column headings, table headers and cells and speaker notes, and the size of lists and tables. The limits are
/// chosen so that the smallest font step of every layout still fits its box (proven by the worst-case sample deck).
/// </summary>
public static class SlideLimits
{
    public const int MaxSlides = 20;
    public const int TitleMaxLength = 80;
    public const int SubtitleMaxLength = 160;
    public const int MaxBullets = 6;
    public const int BulletMaxLength = 160;
    public const int MaxColumnBullets = 5;
    public const int ColumnBulletMaxLength = 120;
    public const int ColumnHeadingMaxLength = 60;
    public const int MinTableColumns = 2;
    public const int MaxTableColumns = 5;
    public const int MinTableRows = 1;
    public const int MaxTableRows = 6;
    public const int TableHeaderMaxLength = 40;
    public const int TableCellMaxLength = 40;
    public const int NotesMaxLength = 800;
    public const int MaxBulletLevel = 1;
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json.Serialization;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Enums;

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// One checked slide of a PowerPoint draft. Which members a layout has is fixed by <see cref="SlidesAnswerReader"/>: a subtitle on the
/// title, section and closing slides, bullets on a bullets slide, a left and a right column on a two-column slide, column headers and
/// rows of text on a table slide, speaker notes on every slide. Stored as JSON exactly in the shape the model answers with.
/// </summary>
/// <param name="Layout">The layout of the slide</param>
/// <param name="Title">The slide title</param>
/// <param name="Subtitle">The subtitle (title, section and closing slides)</param>
/// <param name="Bullets">The bullets (bullets slide)</param>
/// <param name="Left">The left column (two-column slide)</param>
/// <param name="Right">The right column (two-column slide)</param>
/// <param name="Columns">The column headers (table slide)</param>
/// <param name="Rows">The table rows, one text or null per column (table slide)</param>
/// <param name="Notes">The speaker notes, paragraphs separated by a line feed</param>
public sealed record SlidePlan(
    [property: JsonConverter(typeof(SlideLayoutJsonConverter))] SlideLayout Layout,
    string Title,
    string? Subtitle = null,
    IReadOnlyList<SlideBullet>? Bullets = null,
    SlideColumn? Left = null,
    SlideColumn? Right = null,
    IReadOnlyList<string>? Columns = null,
    IReadOnlyList<IReadOnlyList<string?>>? Rows = null,
    string? Notes = null);

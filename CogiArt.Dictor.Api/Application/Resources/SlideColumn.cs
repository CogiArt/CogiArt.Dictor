// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Application.Resources;

/// <summary>
/// One column of a two-column slide.
/// </summary>
/// <param name="Heading">The optional heading above the bullets</param>
/// <param name="Bullets">The bullets of the column, at least one</param>
public sealed record SlideColumn(string? Heading, IReadOnlyList<SlideBullet> Bullets);

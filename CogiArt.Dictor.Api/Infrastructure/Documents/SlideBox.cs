// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Infrastructure.Documents;

/// <summary>
/// A rectangle on a slide in EMU (914 400 per inch, 12 700 per point).
/// </summary>
/// <param name="X">Left edge</param>
/// <param name="Y">Top edge</param>
/// <param name="Width">Width</param>
/// <param name="Height">Height</param>
internal readonly record struct SlideBox(long X, long Y, long Width, long Height)
{
    public const double EmuPerPoint = 12700;

    public double WidthPoints => Width / EmuPerPoint;

    public double HeightPoints => Height / EmuPerPoint;
}

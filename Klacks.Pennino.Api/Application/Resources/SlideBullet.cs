// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Resources;

/// <summary>
/// One checked bullet of a slide.
/// </summary>
/// <param name="Text">The plain text of the bullet</param>
/// <param name="Level">0 for a main bullet, 1 for a bullet indented under the one before</param>
public sealed record SlideBullet(string Text, int Level);

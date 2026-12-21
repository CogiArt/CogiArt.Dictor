// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;

namespace CogiArt.Dictor.Api.Application.Interfaces;

public interface IDeckRenderer
{
    byte[] Render(string title, IReadOnlyList<SlidePlan> slides, DocumentCulture culture);
}

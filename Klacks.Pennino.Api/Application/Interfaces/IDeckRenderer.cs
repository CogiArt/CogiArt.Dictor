// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;

namespace Klacks.Pennino.Api.Application.Interfaces;

public interface IDeckRenderer
{
    byte[] Render(string title, IReadOnlyList<SlidePlan> slides, DocumentCulture culture);
}

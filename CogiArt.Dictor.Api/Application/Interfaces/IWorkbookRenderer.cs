// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;

namespace CogiArt.Dictor.Api.Application.Interfaces;

public interface IWorkbookRenderer
{
    byte[] Render(string title, IReadOnlyList<SheetPlan> sheets, DocumentCulture culture);
}

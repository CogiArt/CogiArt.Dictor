// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;

namespace Klacks.Pennino.Api.Application.Interfaces;

public interface IWorkbookRenderer
{
    byte[] Render(string title, IReadOnlyList<SheetPlan> sheets, DocumentCulture culture);
}

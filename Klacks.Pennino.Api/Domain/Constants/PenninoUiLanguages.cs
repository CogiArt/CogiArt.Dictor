// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Preferences;

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// The UI languages Pennino ships texts for (German, English). Klacks.Common refuses any other language for the stored UI language.
/// </summary>
public static class PenninoUiLanguages
{
    public static IReadOnlyList<string> All { get; } = [UiLanguages.De, UiLanguages.En];
}

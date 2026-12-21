// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Preferences;

namespace CogiArt.Dictor.Api.Domain.Constants;

/// <summary>
/// The UI languages Dictor ships texts for (German, English, French, Italian). CogiArt.Common refuses any other language for the stored UI language.
/// </summary>
public static class DictorUiLanguages
{
    public static IReadOnlyList<string> All { get; } = [UiLanguages.De, UiLanguages.En, UiLanguages.Fr, UiLanguages.It];
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// The document languages the code names on its own: German, the default of a new profile, and English, the language of a document
/// whose recipient speaks a language Pennino does not offer. The full list is <c>DocumentLanguageCatalog</c>.
/// </summary>
public static class DocumentLanguages
{
    public const string German = "de";
    public const string English = "en";
    public const string Default = German;
    public const string Fallback = English;
}

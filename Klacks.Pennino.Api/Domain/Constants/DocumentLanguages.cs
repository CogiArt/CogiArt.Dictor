// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Domain.Constants;

/// <summary>
/// The languages a document and the owner's default can have.
/// </summary>
public static class DocumentLanguages
{
    public const string German = "de";
    public const string English = "en";
    public const string Default = German;

    public static IReadOnlyList<string> All { get; } = [German, English];

    /// <param name="language">A language code from a request or a model answer</param>
    public static bool IsKnown(string? language) => All.Contains(language, StringComparer.Ordinal);
}

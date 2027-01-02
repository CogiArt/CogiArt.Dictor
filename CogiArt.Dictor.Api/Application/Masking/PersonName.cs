// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Collections.Frozen;

namespace CogiArt.Dictor.Api.Application.Masking;

/// <summary>Reads the family name from a whole name: the last word with the small words that belong to it ("von der", "de").</summary>
internal static class PersonName
{
    private static readonly FrozenSet<string> Particles = new[]
    {
        "von", "van", "vom", "der", "den", "de", "di", "da", "du", "del", "della", "dei", "des", "la", "le", "zu", "zur", "zum",
    }.ToFrozenSet(StringComparer.Ordinal);

    /// <param name="name">A name without titles</param>
    /// <returns>True for exactly one given name and a family name of one word with its small words; with more words nobody can tell them apart</returns>
    internal static bool IsGivenAndFamilyName(string name) =>
        name.Split(' ').Length == FamilyNameOf(name).Split(' ').Length + 1;

    /// <param name="name">A name without titles, the given names first</param>
    internal static string FamilyNameOf(string name)
    {
        var words = name.Split(' ');
        var first = words.Length - 1;
        while (first > 0 && Particles.Contains(words[first - 1]))
        {
            first--;
        }

        return string.Join(' ', words[first..]);
    }
}

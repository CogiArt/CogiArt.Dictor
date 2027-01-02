// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.RegularExpressions;
using CogiArt.Common.Api.Llm.Masking;
using CogiArt.Dictor.Api.Application.Masking;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Leaves only the family name of a recipient after a form of address ("Frau", "Monsieur", "Mr"). A model in the cloud sees a name as one
/// code and cannot tell its parts, so it may put the whole name there. A salutation without a form of address stays as it is.
/// </summary>
public static class SalutationName
{
    private const string TitleGroup = "title";

    /// <param name="salutation">The salutation the model wrote, with the real values</param>
    /// <param name="recipient">The lines of the recipient of the same document</param>
    public static string? Shorten(string? salutation, string? recipient)
    {
        if (string.IsNullOrEmpty(salutation))
        {
            return salutation;
        }

        return AddressBlockValues.Read(recipient)
            .Where(value => value.Kind == LlmMaskKind.Name)
            .Select(value => value.Value)
            .OrderByDescending(name => name.Length)
            .Aggregate(salutation, (text, name) => Regex.Replace(
                text,
                $@"(?<{TitleGroup}>(?<!\p{{L}})(?:{AddressBlockValues.Titles})\s+){string.Join(@"\s+", name.Split(' ').Select(Regex.Escape))}(?![\p{{L}}\p{{N}}])",
                match => match.Groups[TitleGroup].Value + PersonName.FamilyNameOf(name),
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
    }
}

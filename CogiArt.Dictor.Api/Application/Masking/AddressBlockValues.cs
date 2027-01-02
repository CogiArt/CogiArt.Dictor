// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.RegularExpressions;
using CogiArt.Common.Api.Llm.Masking;
using CogiArt.Dictor.Api.Application.Services;

namespace CogiArt.Dictor.Api.Application.Masking;

/// <summary>
/// Reads from the lines of a postal address what is replaced before a text goes to a model in the cloud. Above the street a person
/// counts as a name, a company only as its whole line, so that its ordinary words stay readable elsewhere, and so does a name with an
/// ordinary word in it (<see cref="OrdinaryNameWords"/>); a line that is neither (a department, a salutation in general) is left out. Titles, the town and the country are never a value: the form of address and the
/// language of a letter depend on them.
/// </summary>
public static partial class AddressBlockValues
{
    private const char Comma = ',';
    private const string Titles =
        @"herrn?|hr\.|frau|fr\.|familie|fam\.|monsieur|madame|mademoiselle|mme|mlle|m\.|mr\.?|mrs\.?|ms\.?|miss|signora?|signore|sig\.(?:ra)?|famiglia|famille|family"
        + @"|dr\.?|prof\.?|z\.\s?hd?\.(?:\s?v\.)?|c/o|p\.\s?a\.|attn\.?:?|à l['’]attention de";

    /// <param name="block">The lines of an address</param>
    /// <param name="withPostalCode">True for the owner's own address: its postal code also counts where no street stands before it</param>
    public static IEnumerable<LlmMaskValue> Read(string? block, bool withPostalCode = false)
    {
        var lines = (block ?? string.Empty).ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(line => !DraftPlaceholders.Contains(line))
            .ToList();
        var firstPlace = lines.FindIndex(line => Street().IsMatch(line) || PostalCode().IsMatch(line));
        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];
            if (index == 0 || index < firstPlace)
            {
                if (NameOf(line) is { } name)
                {
                    yield return name;
                    continue;
                }
            }

            if (Street().IsMatch(line))
            {
                yield return new LlmMaskValue(LlmMaskKind.Address, line);
            }
            else if (withPostalCode && PostalCode().Match(line) is { Success: true } code)
            {
                yield return new LlmMaskValue(LlmMaskKind.Address, code.Groups[1].Value);
            }
        }
    }

    /// <param name="line">A line that may name somebody, with or without a title and a function behind a comma</param>
    /// <returns>Null when the line names nobody for certain</returns>
    public static LlmMaskValue? NameOf(string line)
    {
        if (Company().IsMatch(line))
        {
            return new LlmMaskValue(LlmMaskKind.Name, line, WholeOnly: true);
        }

        var title = Title().Match(line);
        var name = line[title.Length..].Split(Comma)[0].Trim();
        var words = name.Split(' ');
        if (!Person().IsMatch(name) || (!title.Success && (words.Length == 1 || Office().IsMatch(name))))
        {
            return null;
        }

        var isOrdinary = words.Any(OrdinaryNameWords.All.Contains);
        return isOrdinary && words.Length == 1 ? null : new LlmMaskValue(LlmMaskKind.Name, name, WholeOnly: isOrdinary);
    }

    [GeneratedRegex(@"^(?:(?:" + Titles + @")\s+(?:(?:und|et|and|e)\s+)?)+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Title();

    [GeneratedRegex(@"^(?:\p{Lu}[\p{L}\p{M}'’\-]*\.?|von|van|vom|der|den|de|di|da|du|del|della|dei|des|la|le|zu|zur|zum)(?:\s+(?:\p{Lu}[\p{L}\p{M}'’\-]*\.?|von|van|vom|der|den|de|di|da|du|del|della|dei|des|la|le|zu|zur|zum)){0,3}$", RegexOptions.CultureInvariant)]
    private static partial Regex Person();

    [GeneratedRegex(
        @"(?<![\p{L}\p{N}])(?:AG|SA|GmbH|S[àa]rl|Sagl|S\.?r\.?l\.?|S\.?p\.?A\.?|SAS|KG|OHG|Ltd\.?|Limited|Inc\.?|LLC|plc|e\.\s?V\.|Genossenschaft|Stiftung|Verein)(?![\p{L}\p{N}])",
        RegexOptions.CultureInvariant)]
    private static partial Regex Company();

    [GeneratedRegex(
        @"(?:verwaltung|abteilung|amt|dienste?|versicherung(?:en)?|kasse|bank|schule|gemeinde|kanton|stadt|b[üu]ro|praxis|kanzlei|spital|klinik|team|service|zentrum|damen|herren|office|department|bureau|commune|assurances?|banque|[ée]cole|ufficio|comune|banca|scuola|assicurazion[ei]|messieurs|mesdames)(?![\p{L}\p{N}])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Office();

    [GeneratedRegex(@"^(?:[^\d@]*\p{L}{3}[^\d@]*\s\d{1,4}\s?[a-zA-Z]?|\d{1,3}[a-zA-Z]?,?\s+\p{L}{3}[^\d@]*)$", RegexOptions.CultureInvariant)]
    private static partial Regex Street();

    [GeneratedRegex(@"^(?:[A-Z]{1,2}-)?(\d{4,5})\s+\p{L}", RegexOptions.CultureInvariant)]
    private static partial Regex PostalCode();
}

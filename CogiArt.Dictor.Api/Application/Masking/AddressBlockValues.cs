// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.RegularExpressions;
using CogiArt.Common.Api.Llm.Masking;
using CogiArt.Dictor.Api.Application.Services;

namespace CogiArt.Dictor.Api.Application.Masking;

/// <summary>
/// Reads from the lines of a postal address what is replaced before a text goes to a model in the cloud. Above the street a person
/// counts as a name, a company only as its whole line, so that its ordinary words stay readable elsewhere, and so does a name with an
/// ordinary word in it (<see cref="OrdinaryNameWords"/>) or one that begins with a kind of business (<see cref="BusinessWords"/>); a line with two people
/// gives both; a line that is neither (a department, a salutation in general) is left out. Titles, the town and the country are never a value: the form of address and the
/// language of a letter depend on them.
/// </summary>
public static partial class AddressBlockValues
{
    private const char Comma = ',';
    private const char Ampersand = '&';
    private const int MaxGivenNames = 2;
    internal const string Titles =
        @"herrn?|hr\.|frau|fr\.|familie|fam\.|monsieur|madame|mademoiselle|mme|mlle|m\.|mr\.?|mrs\.?|ms\.?|miss|signora?|signore|sig\.(?:ra)?|famiglia|famille|family"
        + @"|dr\.?|prof\.?|pd|med\.|dent\.|vet\.|iur\.|jur\.|phil\.|lic\.|rer\.|nat\.|pol\.|oec\.|theol\.|sc\.|techn\.|h\.\s?c\.|habil\.|mag\.|dipl\.(?:-ing\.)?|ing\.|arch\.|msc|bsc"
        + @"|mba|phd|eth|fh|hsg|me|ma[iî]tre|avv\.|dott\.(?:ssa)?|geom\.|do[ck]tor|docteure?|dottor(?:e|essa)|professor(?:in)?|professeure?"
        + @"|professor(?:e|essa)|pfarrer(?:in)?|präsident(?:in)?|direktor(?:in)?|direct(?:or|eur|rice)|dirett(?:ore|rice)|z\.\s?hd?\.(?:\s?v\.)?|c/o|p\.\s?a\.|attn\.?:?|à l['’]attention de";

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
                var names = NamesOf(line).ToList();
                foreach (var name in names)
                {
                    yield return name;
                }

                if (names.Count > 0)
                {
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

    /// <param name="line">A line that may name one or two people, with or without titles, degrees and a function behind a comma</param>
    /// <returns>Nothing when the line names nobody for certain</returns>
    private static IEnumerable<LlmMaskValue> NamesOf(string line)
    {
        var parts = line.Split(Comma, StringSplitOptions.TrimEntries);
        if (parts.Length > 1 && (Company().IsMatch(parts[0]) || BusinessWords.All.Contains(parts[0].Split(' ')[0])))
        {
            return NamesOf(parts[0]).Concat(parts[1..].Select(Plain).Where(person => person.HasTitle).Select(ValueOf).OfType<LlmMaskValue>());
        }

        if (Partners().IsMatch(line))
        {
            return [new LlmMaskValue(LlmMaskKind.Name, line, WholeOnly: true)];
        }

        if (Company().IsMatch(line))
        {
            return [new LlmMaskValue(LlmMaskKind.Name, line, WholeOnly: true)];
        }

        var text = FamilyNameLast(line);
        var words = text.Split(' ');
        if (BusinessWords.All.Contains(words[0]))
        {
            return words.Length == 1 ? [] : [new LlmMaskValue(LlmMaskKind.Name, text, WholeOnly: true)];
        }

        var people = Joiner().Split(text).Select(Plain).Where(person => person.Name.Length > 0).ToList();
        if (people.Count > 1 && text.Contains(Ampersand) && people.TrueForAll(person => !person.HasTitle && !person.Name.Contains(' ')))
        {
            return [new LlmMaskValue(LlmMaskKind.Name, text, WholeOnly: true)];
        }

        var shared = people.Count > 1 && people[^1].Name.Contains(' ') ? ' ' + PersonName.FamilyNameOf(people[^1].Name) : string.Empty;
        return people
            .Select(person => person.HasTitle || person.Name.Contains(' ') || Office().IsMatch(person.Name) ? person : person with { Name = person.Name + shared })
            .Select(ValueOf).OfType<LlmMaskValue>();
    }

    private static LlmMaskValue? ValueOf((string Name, bool HasTitle) person)
    {
        if (Function().IsMatch(person.Name) || !Person().IsMatch(person.Name) || (!person.HasTitle && Office().IsMatch(person.Name)))
        {
            return null;
        }

        var words = person.Name.Split(' ');
        var isOrdinary = words.Any(OrdinaryNameWords.All.Contains);
        return isOrdinary && words.Length == 1 ? null : new LlmMaskValue(LlmMaskKind.Name, person.Name, WholeOnly: isOrdinary);
    }

    private static string FamilyNameLast(string line)
    {
        var parts = line.Split(Comma, 2, StringSplitOptions.TrimEntries);
        if (parts.Length == 1)
        {
            return line;
        }

        var (family, given) = (Plain(parts[0]).Name, Plain(parts[1]).Name);
        return family == PersonName.FamilyNameOf(family) && given.Split(' ').Length <= MaxGivenNames && Person().IsMatch(given) && !Office().IsMatch(given)
            ? $"{given} {family}"
            : parts[0];
    }

    private static (string Name, bool HasTitle) Plain(string text)
    {
        var title = Title().Match(text + ' ');
        return (Degrees().Replace(' ' + (text + ' ')[title.Length..].Trim(), string.Empty).Trim(), title.Success);
    }

    [GeneratedRegex(@"^(?:(?:" + Titles + @")(?:\s+|(?<=\.)(?=\p{L}))(?:(?:und|et|and|e)\s+)?)+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Title();

    [GeneratedRegex(@"^(?:\p{Lu}[\p{L}\p{M}'’\-]*\.?|von|van|vom|der|den|de|di|da|du|del|della|dei|des|la|le|zu|zur|zum)(?:\s+(?:\p{Lu}[\p{L}\p{M}'’\-]*\.?|von|van|vom|der|den|de|di|da|du|del|della|dei|des|la|le|zu|zur|zum)){0,6}$", RegexOptions.CultureInvariant)]
    private static partial Regex Person();

    [GeneratedRegex(@"(?:\s+(?:MSc|BSc|MBA|PhD|Ph\.\s?D\.|M\.\s?A\.|B\.\s?A\.|LL\.\s?M\.|MAS|CAS|ETH|FH|HF|HSG|EPFL|MD|Jr\.?|Sr\.?))+$", RegexOptions.CultureInvariant)]
    private static partial Regex Degrees();

    [GeneratedRegex(@"\s(?:&|und|et|e|and)\s+(?:Partner|Söhne|Sohn|Töchter|Co\.?|Cie\.?|Associés|Fils|Figli|Associati|Partners|Sons|Brothers)$", RegexOptions.CultureInvariant)]
    private static partial Regex Partners();

    [GeneratedRegex(@"^(?:la\s|le\s|l['’])\s*\p{L}+$", RegexOptions.CultureInvariant)]
    private static partial Regex Function();

    [GeneratedRegex(@"\s+(?:und|et|e|and|&)\s+", RegexOptions.CultureInvariant)]
    private static partial Regex Joiner();

    [GeneratedRegex(
        @"(?<![\p{L}\p{N}])(?:AG|SA|GmbH|S[àa]rl|Sagl|S\.?r\.?l\.?|S\.?p\.?A\.?|SAS|KG|OHG|Ltd\.?|Limited|Inc\.?|LLC|plc|e\.\s?V\.|Genossenschaft|Stiftung|Verein)(?![\p{L}\p{N}])",
        RegexOptions.CultureInvariant)]
    private static partial Regex Company();

    [GeneratedRegex(
        @"(?:verwaltung|abteilung|amt|dienste?|versicherung(?:en)?|kasse|bank|schule|gemeinde|kanton|stadt|b[üu]ro|praxis|kanzlei|spital|klinik|team|service|zentrum|resources|personal|direktion|leitung|redaktion|sekretariat|empfang|vorstand|eltern|(?:vermieter|mieter|nachbar|kunden?|leiter|direktor|präsident|chef|manager|inhaber|berater|anwalt|sekretär)(?:in|innen|n|schaft)?|damen|herren|office|department|bureau|commune|assurances?|banque|[ée]cole|ufficio|comune|banca|scuola|assicurazion[ei]|messieurs|mesdames)(?![\p{L}\p{N}])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Office();

    [GeneratedRegex(@"^(?:[^\d@]*\p{L}{3}[^\d@]*\s\d{1,4}\s?[a-zA-Z]?|\d{1,3}[a-zA-Z]?,?\s+\p{L}{3}[^\d@]*)$", RegexOptions.CultureInvariant)]
    private static partial Regex Street();

    [GeneratedRegex(@"^(?:[A-Z]{1,2}-)?(\d{4,5})\s+\p{L}", RegexOptions.CultureInvariant)]
    private static partial Regex PostalCode();
}

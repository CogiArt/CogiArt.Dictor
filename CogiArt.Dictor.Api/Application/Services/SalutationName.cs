// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.RegularExpressions;
using CogiArt.Dictor.Api.Application.Masking;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// Leaves only the family name after a form of address ("Frau", "Monsieur", "Mr"). A model in the cloud sees a name as one code and cannot
/// tell its parts, so it may put the whole name there. The whole name stays when it is not exactly one given name and a family name, when
/// the order gives the salutation with it, and when two people would get the same form of address.
/// </summary>
public static partial class SalutationName
{
    private const string TitleGroup = "title";
    private const string LineGroup = "line";
    private const string PersonGroup = "person";
    private const string Greetings =
        @"sehr geehrte[rs]?|geehrte[rs]?|geschätzte[rs]?|werte[rs]?|liebe[rs]?|guten (?:tag|morgen|abend)|grüezi|hallo|ch[eè]re?s?|bonjour|bonsoir|gentil[ei]|gentilissim[ao]"
        + @"|egregi[ao]?|car[aoie]|buongiorno|buonasera|dear|hello|hi|good (?:morning|afternoon|evening)";

    /// <param name="salutation">The salutation with the real values</param>
    /// <param name="names">The names the model saw as codes only</param>
    /// <param name="order">What the person wrote</param>
    public static string? Shorten(string? salutation, IReadOnlyCollection<string> names, string order)
    {
        if (string.IsNullOrEmpty(salutation))
        {
            return salutation;
        }

        var addressed = new List<string>();
        var shortened = names
            .Where(name => salutation.Contains(name, StringComparison.OrdinalIgnoreCase) && PersonName.IsGivenAndFamilyName(name) && !IsAskedFor(name, order))
            .Aggregate(salutation, (text, name) => Regex.Replace(text, WithTitle(name), match => Kept(match, name), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
        return addressed.Exists(one => shortened.Split(one, StringSplitOptions.None).Length > 2) ? salutation : shortened;

        string Kept(Match match, string name)
        {
            addressed.Add(match.Groups[TitleGroup].Value + PersonName.FamilyNameOf(name));
            return addressed[^1];
        }
    }

    /// <param name="body">An e-mail, which has no field for its recipient: its salutation is the first line behind "Subject: ..." and the like, and the
    /// next one when it is a salutation too</param>
    /// <param name="names">The names the model saw as codes only</param>
    /// <param name="order">What the person wrote</param>
    public static string ShortenInMail(string body, IReadOnlyCollection<string> names, string order)
    {
        var (start, end) = SalutationOf(body);
        return body[..start] + Shorten(body[start..end], names, order) + body[end..];
    }

    /// <param name="body">An e-mail, or the beginning of one</param>
    /// <returns>Everyone its salutation addresses with a form of address ("Frau Müsterli"); nothing for any other text</returns>
    public static IReadOnlyList<string> AddressedInMail(string body)
    {
        var (start, end) = SalutationOf(body);
        return body[start..end].Split([',', '!', '\n'], StringSplitOptions.TrimEntries)
            .Select(part => Addressee().Match(part))
            .Where(match => match.Success)
            .Select(match => match.Groups[PersonGroup].Value)
            .ToList();
    }

    private static (int Start, int End) SalutationOf(string body)
    {
        var line = FirstLine().Match(body).Groups[LineGroup];
        if (!Salutation().IsMatch(line.Value))
        {
            return (0, 0);
        }

        var end = line.Index + line.Length;
        var next = NextLine().Match(body, end);
        return (line.Index, end + (Salutation().IsMatch(next.Groups[LineGroup].Value) ? next.Length : 0));
    }

    private static string WithTitle(string name) =>
        $@"(?<{TitleGroup}>(?<!\p{{L}})(?:{AddressBlockValues.Titles})\s+){Regex.Escape(name)}(?![\p{{L}}\p{{N}}])";

    private static bool IsAskedFor(string name, string order) =>
        WholeNameWish().IsMatch(order)
        || Regex.IsMatch(order, $@"(?<!\p{{L}})(?:{Greetings}|anrede|salutation)[\s:«""„“]+(?:(?:{AddressBlockValues.Titles})\s+)+{Regex.Escape(name)}(?![\p{{L}}\p{{N}}])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    [GeneratedRegex(@"\A(?:[^\S\n]*\n|\*{0,2}\p{L}[\p{L}\-]{0,11}\*{0,2}[ \u00a0]?:\*{0,2}[ \t][^\n]*\n)*(?<" + LineGroup + @">[^\r\n]*)", RegexOptions.CultureInvariant)]
    private static partial Regex FirstLine();

    [GeneratedRegex(@"\G\r?\n(?<" + LineGroup + @">[^\r\n]*)", RegexOptions.CultureInvariant)]
    private static partial Regex NextLine();

    [GeneratedRegex(
        @"(?<=^|[.!?\n])(?![^.!?\n]*(?<!\p{L})(?:nicht(?! nur(?!\p{L}))|pas|non|not)(?!\p{L}))"
        + @"(?=[^.!?\n]*(?:anred|anzured|ansprech|anzusprech|(?<!\p{L})(?:sprich|rede)(?!\p{L})[^.!?\n]*(?<!\p{L})an(?!\p{L})|begrüss|begrüß|salu|greet|address|adress|rivolg))"
        + @"[^.!?\n]*(?:(?:voll|ganz)e[mn] namen|nicht nur (?:mit )?(?:de[mn] )?nachname|vor- und nachname|nom complet|prénom et (?:le |son )?nom|nome completo|nome e cognome|full name|first and last name)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WholeNameWish();

    [GeneratedRegex("^(?:(?:" + Greetings + @")\s+)?(?<" + PersonGroup + ">(?:" + AddressBlockValues.Titles + @")\s.+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Addressee();

    [GeneratedRegex(
        "^(?:(?:" + Greetings + @")\s+(?:" + AddressBlockValues.Titles + @")\s|(?:" + AddressBlockValues.Titles + @")\s.*[,!]\s*$)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Salutation();
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Reads the document language of a draft answer: <c>language</c>, the optional <c>requestedLanguage</c> (a language the person
/// explicitly asked for, ISO 639-1) and the optional <c>recipientCountry</c> (ISO 3166-1 alpha-2), and checks them against
/// <see cref="DocumentLanguageRule"/>. A malformed code or, while <c>strict</c>, a language that contradicts the rule throws
/// <see cref="FormatException"/> with an English message for the model's retry. On the last answer (not <c>strict</c>) an offered
/// language that contradicts the rule is kept so the order never fails over the language; the result then names the expected language.
/// </summary>
public static class PlanLanguageReader
{
    private const int CodeLength = 2;

    /// <param name="root">The draft answer</param>
    /// <param name="defaultLanguage">The default language of the person's details</param>
    /// <param name="strict">True refuses a contradicting language; false keeps the model's language when Pennino offers it</param>
    /// <returns>The document language, the language Pennino could not offer and the language the rule expected when the draft kept another</returns>
    public static PlanLanguage Read(JsonElement root, string defaultLanguage, bool strict)
    {
        var language = PlanAnswerParser.OptionalString(root, PlanAnswerKeys.Language, ProfileLimits.LanguageMaxLength);
        var requested = RequestedLanguageCode(root);
        var country = CountryCode(root);
        var decision = DocumentLanguageRule.Decide(requested, country, defaultLanguage);

        if (decision.Language is not { } expected)
        {
            if (DocumentLanguageCatalog.IsKnown(language))
            {
                return new PlanLanguage(language!, null, null);
            }

            return strict ? throw new FormatException(UnknownLanguageMessage()) : new PlanLanguage(defaultLanguage, null, null);
        }

        if (language is null || language == expected)
        {
            return new PlanLanguage(expected, decision.Fallback, null);
        }

        if (strict)
        {
            throw new FormatException(
                $"\"language\" must be \"{expected}\" ({DocumentLanguageCatalog.EnglishName(expected)}) here: {Reason(requested, country, decision.Fallback)} "
                + $"Write every field and the body in {DocumentLanguageCatalog.EnglishName(expected)}.");
        }

        return DocumentLanguageCatalog.IsKnown(language)
            ? new PlanLanguage(language, null, expected)
            : new PlanLanguage(expected, decision.Fallback, null);
    }

    private static string Reason(string? requested, string? country, string? fallback)
    {
        var reason = requested is not null ? "the person asked for this language."
            : country is not null ? $"the recipient's country {country} decides, not the language of the person's text."
            : "without a recipient country the default language of the person's details applies, not the language of the person's text.";
        return fallback is null ? reason : $"{reason} Pennino does not offer \"{fallback}\", so the document is English.";
    }

    private static string UnknownLanguageMessage() =>
        $"\"language\" must be one of: {string.Join(", ", DocumentLanguageCatalog.Codes)}.";

    private static string? RequestedLanguageCode(JsonElement root)
    {
        var code = PlanAnswerParser.OptionalString(root, PlanAnswerKeys.RequestedLanguage, ProfileLimits.LanguageMaxLength);
        if (string.IsNullOrEmpty(code))
        {
            return null;
        }

        var lower = code.ToLowerInvariant();
        return lower.Length == CodeLength && lower.All(char.IsAsciiLetterLower)
            ? lower
            : throw new FormatException("\"requestedLanguage\" must be an ISO 639-1 code such as \"fr\", or left out.");
    }

    private static string? CountryCode(JsonElement root)
    {
        var code = PlanAnswerParser.OptionalString(root, PlanAnswerKeys.RecipientCountry, ProfileLimits.CountryLength);
        if (string.IsNullOrEmpty(code))
        {
            return null;
        }

        var upper = code.ToUpperInvariant();
        return upper.Length == CodeLength && upper.All(char.IsAsciiLetterUpper)
            ? upper
            : throw new FormatException("\"recipientCountry\" must be an ISO 3166-1 alpha-2 code such as \"GB\", or left out.");
    }
}

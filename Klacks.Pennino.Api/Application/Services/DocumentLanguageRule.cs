// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Decides the language of a document. The document follows its recipient, never the language the person dictated or typed in:
/// (1) a language the person explicitly asked for wins; (2) otherwise the recipient's country decides when it has one language
/// (<see cref="RecipientCountryLanguages"/>); for a country with several languages the model decides from the recipient's address
/// (Lugano gives Italian, Lausanne French) and otherwise keeps the default; (3) without a known recipient country, or with a country
/// in neither list, the default language of the person's details applies. A language Pennino does not offer gives English with that language as fallback note.
/// </summary>
public static class DocumentLanguageRule
{
    /// <param name="requestedLanguage">The language the person explicitly asked for, null when none</param>
    /// <param name="recipientCountry">The recipient's country code, null when unknown</param>
    /// <param name="defaultLanguage">The default language of the person's details</param>
    public static LanguageDecision Decide(string? requestedLanguage, string? recipientCountry, string defaultLanguage)
    {
        if (requestedLanguage is not null)
        {
            return Offered(requestedLanguage);
        }

        if (RecipientCountryLanguages.Of(recipientCountry) is { } countryLanguage)
        {
            return Offered(countryLanguage);
        }

        return RecipientCountryLanguages.IsMultilingual(recipientCountry)
            ? new LanguageDecision(null, null)
            : new LanguageDecision(defaultLanguage, null);
    }

    private static LanguageDecision Offered(string language) =>
        DocumentLanguageCatalog.IsKnown(language)
            ? new LanguageDecision(language, null)
            : new LanguageDecision(DocumentLanguages.Fallback, language);
}

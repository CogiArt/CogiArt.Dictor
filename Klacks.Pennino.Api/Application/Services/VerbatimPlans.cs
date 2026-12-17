// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// The draft plan of a verbatim order: the owner's text of the current round is the body, unchanged. A note and a Markdown file get
/// their title from the first line; a letter gets no subject, salutation or closing (the owner's text is the complete letter text).
/// </summary>
public static class VerbatimPlans
{
    /// <param name="templateKey">The template the owner chose (letter, note or markdown)</param>
    /// <param name="text">The owner's text of the current round</param>
    /// <param name="language">The owner's default language</param>
    public static DraftPlan Build(string templateKey, string text, string language)
    {
        var fields = templateKey == TemplateKeys.Letter ? new DraftFields { Language = language } : new DraftFields { Title = OrderTitle.From(text), Language = language };
        return new DraftPlan(templateKey, language, fields, text, ComposerKind.Verbatim);
    }
}

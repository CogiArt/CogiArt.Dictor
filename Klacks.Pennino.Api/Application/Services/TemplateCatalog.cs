// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// The templates an order can use, with the i18n keys of their names and descriptions. For now only the Swiss German letter.
/// </summary>
public static class TemplateCatalog
{
    public static IReadOnlyList<TemplateResponse> All { get; } =
    [
        new(TemplateKeys.LetterDe, "templates.letterDe.name", "templates.letterDe.description"),
    ];

    /// <param name="key">A template key from a request</param>
    public static bool IsKnown(string? key) => All.Any(template => string.Equals(template.Key, key, StringComparison.Ordinal));
}

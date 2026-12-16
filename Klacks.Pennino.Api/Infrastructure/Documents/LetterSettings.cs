// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Infrastructure.Documents;

/// <summary>
/// Configuration of the letter date line (section <c>Letter</c>): the place before the date (empty writes the date only) and the
/// culture whose month names are used.
/// </summary>
public sealed class LetterSettings
{
    public const string SectionName = "Letter";
    public const string DefaultCultureName = "de-CH";

    public string Place { get; set; } = string.Empty;

    public string CultureName { get; set; } = DefaultCultureName;
}

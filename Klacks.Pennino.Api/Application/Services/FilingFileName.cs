// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Text;
using Klacks.Pennino.Api.Application.Constants;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// The download name of a released letter: the subject with every character that is not a letter or digit replaced by a hyphen
/// (runs collapsed, at most <see cref="MaxSubjectLength"/> characters), an underscore, the date and <c>.docx</c>, for example
/// <c>Kündigung-Mietvertrag_2026-12-16.docx</c>. A subject without letters or digits gives <see cref="FallbackName"/>.
/// </summary>
public static class FilingFileName
{
    public const int MaxSubjectLength = 80;
    public const string FallbackName = "Brief";

    private const char Replacement = '-';
    private const char DateSeparator = '_';
    private const string DateFormat = "yyyy-MM-dd";

    /// <param name="subject">The subject of the released draft</param>
    /// <param name="date">The local date of the release</param>
    public static string Build(string subject, DateOnly date)
    {
        var name = new StringBuilder();
        foreach (var character in subject.Normalize(NormalizationForm.FormC))
        {
            if (char.IsLetterOrDigit(character))
            {
                name.Append(character);
            }
            else if (name.Length > 0 && name[^1] != Replacement)
            {
                name.Append(Replacement);
            }
        }

        var cleaned = name.ToString().Trim(Replacement);
        if (cleaned.Length > MaxSubjectLength)
        {
            cleaned = cleaned[..MaxSubjectLength].TrimEnd(Replacement);
        }

        if (cleaned.Length == 0)
        {
            cleaned = FallbackName;
        }

        return cleaned + DateSeparator + date.ToString(DateFormat, CultureInfo.InvariantCulture) + FileExtensions.Docx;
    }
}

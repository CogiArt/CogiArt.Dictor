// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Text;
using CogiArt.Dictor.Api.Application.Constants;

namespace CogiArt.Dictor.Api.Application.Services;

/// <summary>
/// The download name of a released document: the subject with every character that is not a letter or digit replaced by a hyphen
/// (runs collapsed, at most <see cref="MaxSubjectLength"/> characters), an underscore, the date and the extension, for example
/// <c>Kündigung-Mietvertrag_2026-12-16.docx</c>. A subject without letters or digits gives the template's fallback name.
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
    /// <param name="extension">The extension with its dot</param>
    /// <param name="fallbackName">The stem when the subject has no letters or digits</param>
    public static string Build(string subject, DateOnly date, string extension = FileExtensions.Docx, string fallbackName = FallbackName)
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
            cleaned = fallbackName;
        }

        return cleaned + DateSeparator + date.ToString(DateFormat, CultureInfo.InvariantCulture) + extension;
    }
}

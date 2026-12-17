// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text;
using Klacks.Pennino.Api.Domain.Constants;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Makes the shown name of an uploaded file: only the last path segment, control characters and angle brackets removed, cut to the
/// column length. The name is shown and given to the model as a label; it is never used as a path.
/// </summary>
public static class AttachmentNames
{
    private const string Fallback = "attachment";
    private static readonly char[] PathSeparators = ['/', '\\'];

    /// <param name="uploaded">The name the browser sent</param>
    public static string Shown(string? uploaded)
    {
        var name = uploaded ?? string.Empty;
        var cut = name.LastIndexOfAny(PathSeparators);
        if (cut >= 0)
        {
            name = name[(cut + 1)..];
        }

        var clean = new StringBuilder(name.Length);
        foreach (var character in name)
        {
            if (!char.IsControl(character) && character is not ('<' or '>' or '"'))
            {
                clean.Append(character);
            }
        }

        var result = clean.ToString().Trim();
        if (result.Length > AttachmentLimits.FileNameMaxLength)
        {
            result = result[..AttachmentLimits.FileNameMaxLength];
        }

        return result.Length == 0 ? Fallback : result;
    }
}

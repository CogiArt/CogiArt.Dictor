// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// Checks and normalises the base URL of the model setting: absolute http or https, without user info, query or fragment, ending
/// with a slash. Local and private hosts are allowed on purpose (a local model is essential).
/// </summary>
public static class LlmBaseUrl
{
    private const char PathSeparator = '/';

    /// <param name="value">The URL as typed</param>
    /// <param name="normalized">The URL with a trailing slash</param>
    /// <returns>False when the URL is not acceptable</returns>
    public static bool TryNormalize(string? value, out string normalized)
    {
        normalized = string.Empty;
        if (!Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || uri.UserInfo.Length > 0
            || uri.Query.Length > 0
            || uri.Fragment.Length > 0
            || uri.Host.Length == 0)
        {
            return false;
        }

        var text = uri.GetLeftPart(UriPartial.Path);
        normalized = text.EndsWith(PathSeparator) ? text : text + PathSeparator;
        return true;
    }
}

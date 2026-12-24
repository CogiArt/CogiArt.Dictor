// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.AppLink.Protocol;
using CogiArt.Common.Api.Hosting;
using CogiArt.Dictor.Api.Application.Services;

namespace CogiArt.Dictor.Api.Presentation.Hosting;

/// <summary>
/// The origin the owner's browser comes back to after a sign-in at the house. On this computer it is exactly the canonical address
/// (<see cref="CanonicalLocalAddress"/>), because the session cookie belongs to that name alone; in the server mode there is none, the
/// library takes the public origin. An address no browser can be sent back to gives none, and pairing then says so.
/// </summary>
public static class DictorReturnOrigin
{
    private const string AllowedHostsKey = "AllowedHosts";
    private const char ListSeparator = ';';

    /// <param name="configuration">The application configuration with the binding URLs and the accepted host names</param>
    /// <returns>The origin without a trailing slash, or null</returns>
    public static string? Of(IConfiguration configuration)
    {
        if (DictorHostingMode.Read(configuration) == KcHostingMode.Server)
        {
            return null;
        }

        var allowedHosts = (configuration[AllowedHostsKey] ?? string.Empty)
            .Split(ListSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return AppLinkReturnOrigin.Normalize(CanonicalLocalAddress.Of(configuration[LocalBindingCheck.UrlsKey], allowedHosts));
    }
}

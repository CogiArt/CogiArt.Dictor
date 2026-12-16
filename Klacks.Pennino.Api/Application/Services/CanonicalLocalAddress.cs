// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;

namespace Klacks.Pennino.Api.Application.Services;

/// <summary>
/// The one address Pennino is opened under, so the browser keeps a single origin (its storage and the session cookie belong to one
/// origin): the first binding URL whose host is a loopback IP address, when it has a fixed port and its host is accepted by the host
/// filtering; otherwise there is none and nothing is forwarded. Only the host name <c>localhost</c> is forwarded to it. The address
/// comes from the configuration alone, never from a request.
/// </summary>
public static class CanonicalLocalAddress
{
    public const string LocalhostName = "localhost";

    private const string AnyHost = "*";
    private const int DynamicPort = 0;
    private const char ListSeparator = ';';

    /// <param name="urls">The binding URLs separated by semicolons</param>
    /// <param name="allowedHosts">The host names the host filtering accepts; <c>*</c> accepts every host</param>
    /// <returns>The canonical address without a trailing slash, or null when nothing is forwarded</returns>
    public static string? Of(string? urls, IEnumerable<string> allowedHosts)
    {
        foreach (var url in (urls ?? string.Empty).Split(ListSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
                || !IPAddress.TryParse(uri.DnsSafeHost, out var address)
                || !IPAddress.IsLoopback(address))
            {
                continue;
            }

            if (uri.Port == DynamicPort)
            {
                return null;
            }

            var accepted = allowedHosts.Any(host =>
                string.Equals(host, AnyHost, StringComparison.Ordinal)
                || string.Equals(host, uri.Host, StringComparison.OrdinalIgnoreCase));
            return accepted ? uri.GetLeftPart(UriPartial.Authority) : null;
        }

        return null;
    }

    /// <summary>True for the host name <c>localhost</c> in any case, without a port; any other name is false.</summary>
    /// <param name="host">The host of a request, without its port</param>
    public static bool IsForwardedHost(string host) => string.Equals(host, LocalhostName, StringComparison.OrdinalIgnoreCase);
}

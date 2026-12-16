// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;

namespace Klacks.Pennino.Api.Presentation.Hosting;

/// <summary>
/// The start gate for the network binding: Pennino listens only on this computer. Every binding URL (<c>urls</c>, also from
/// <c>ASPNETCORE_URLS</c> and <c>--urls</c>) must name a loopback IP address or <c>localhost</c>; at least one must be configured
/// (<c>appsettings.json</c> names <c>http://127.0.0.1:5090</c>). The port settings (<c>http_ports</c>, <c>https_ports</c>), which listen on
/// every interface, and any Kestrel endpoint from the configuration (<c>Kestrel:Endpoints</c>) are refused outright.
/// </summary>
public static class LocalBindingCheck
{
    public const string UrlsKey = "urls";

    private const string HttpPortsKey = "http_ports";
    private const string HttpsPortsKey = "https_ports";
    private const string KestrelEndpointsKey = "Kestrel:Endpoints";
    private const string LocalhostName = "localhost";
    private const char ListSeparator = ';';
    private const string StartRefusedPrefix = "Pennino listens only on loopback and does not start: ";
    private const string ProblemSeparator = " ";

    /// <param name="configuration">The application configuration</param>
    /// <returns>One sentence per problem; empty when the binding is loopback only</returns>
    public static IReadOnlyList<string> FindProblems(IConfiguration configuration)
    {
        var problems = new List<string>();
        var urls = (configuration[UrlsKey] ?? string.Empty)
            .Split(ListSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (urls.Length == 0)
        {
            problems.Add($"No binding URL is configured in '{UrlsKey}'.");
        }

        problems.AddRange(urls.Where(url => !IsLoopbackUrl(url)).Select(url => $"The binding URL '{url}' is not loopback."));
        if (!string.IsNullOrWhiteSpace(configuration[HttpPortsKey]))
        {
            problems.Add($"'{HttpPortsKey}' listens on every interface.");
        }

        if (!string.IsNullOrWhiteSpace(configuration[HttpsPortsKey]))
        {
            problems.Add($"'{HttpsPortsKey}' listens on every interface.");
        }

        if (configuration.GetSection(KestrelEndpointsKey).GetChildren().Any())
        {
            problems.Add($"Kestrel endpoints from '{KestrelEndpointsKey}' are not allowed.");
        }

        return problems;
    }

    /// <summary>Stops the start with an exception when <see cref="FindProblems"/> finds any problem.</summary>
    /// <param name="configuration">The application configuration</param>
    public static void ThrowUnlessLoopback(IConfiguration configuration)
    {
        var problems = FindProblems(configuration);
        if (problems.Count > 0)
        {
            throw new InvalidOperationException(StartRefusedPrefix + string.Join(ProblemSeparator, problems));
        }
    }

    /// <param name="url">A binding URL</param>
    public static bool IsLoopbackUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return false;
        }

        return string.Equals(uri.DnsSafeHost, LocalhostName, StringComparison.OrdinalIgnoreCase)
            || (IPAddress.TryParse(uri.DnsSafeHost, out var address) && IPAddress.IsLoopback(address));
    }
}

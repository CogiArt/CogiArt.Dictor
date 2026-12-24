// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Presentation.Hosting;
using CogiArt.Dictor.Tests.Architecture;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>Where a browser comes back to after the house: the canonical address on this computer, nothing of its own on a server.</summary>
[TestFixture]
public class DictorReturnOriginTests
{
    private const string Hosts = "localhost;127.0.0.1";

    [Test]
    public void The_shipped_settings_lead_back_to_the_canonical_address()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(RepositoryPaths.ApiRoot(), "appsettings.json"))
            .Build();

        DictorReturnOrigin.Of(configuration).ShouldBe("http://127.0.0.1:5090");
    }

    [TestCase("http://localhost:5090;http://127.0.0.1:6001/", Hosts, "http://127.0.0.1:6001")]
    [TestCase("http://127.0.0.1:0", Hosts, null)]
    [TestCase("http://127.0.0.2:5090", "*", null)]
    [TestCase("http://127.0.0.1:5090", "example.test", null)]
    [TestCase(null, null, null)]
    public void Only_an_address_a_browser_keeps_is_a_return_origin(string? urls, string? hosts, string? expected) =>
        DictorReturnOrigin.Of(Settings(("urls", urls), ("AllowedHosts", hosts))).ShouldBe(expected);

    [Test]
    public void A_server_leaves_it_to_its_public_origin() =>
        DictorReturnOrigin.Of(Settings(
            ("urls", "http://127.0.0.1:5090"), ("AllowedHosts", Hosts), (DictorHostingMode.ModeKey, "Server"))).ShouldBeNull();

    private static IConfiguration Settings(params (string Key, string? Value)[] values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values.Select(value => KeyValuePair.Create(value.Key, value.Value))).Build();
}

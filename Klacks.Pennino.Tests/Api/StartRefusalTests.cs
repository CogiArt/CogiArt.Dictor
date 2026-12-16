// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Persistence;
using Klacks.Pennino.Api.Presentation.Hosting;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// The real application refuses to start on a binding beyond loopback and on a database whose name does not start with <c>pennino</c>.
/// The foreign database is named on port 1, where nothing listens, so even a broken gate could not reach it.
/// </summary>
[TestFixture]
public class StartRefusalTests
{
    private const string ForeignDatabase = "Host=127.0.0.1;Port=1;Database=klacks;Username=postgres;Password=admin;Timeout=1";
    private const string ConnectionStringKey = "ConnectionStrings:" + PenninoDatabaseSetup.ConnectionStringName;

    [TestCase("http://0.0.0.0:5090")]
    [TestCase("http://*:5090")]
    [TestCase("http://+:5090")]
    [TestCase("http://192.168.1.20:5090")]
    [TestCase("http://127.0.0.1:5090;http://[::]:5091")]
    public void The_application_refuses_a_binding_beyond_loopback(string urls)
    {
        using var factory = new PenninoApiFactory(settings: new Dictionary<string, string?> { [LocalBindingCheck.UrlsKey] = urls });

        var exception = Should.Throw<InvalidOperationException>(() => factory.CreateClient());

        exception.Message.ShouldContain("loopback");
    }

    [TestCase("http_ports", "5090")]
    [TestCase("https_ports", "5091")]
    [TestCase("Kestrel:Endpoints:Http:Url", "http://127.0.0.1:5092")]
    public void The_application_refuses_port_settings_and_kestrel_endpoints(string key, string value)
    {
        using var factory = new PenninoApiFactory(settings: new Dictionary<string, string?> { [key] = value });

        Should.Throw<InvalidOperationException>(() => factory.CreateClient()).Message.ShouldContain("loopback");
    }

    [Test]
    public void The_application_refuses_a_database_that_is_not_pennino()
    {
        using var factory = new PenninoApiFactory(settings: new Dictionary<string, string?> { [ConnectionStringKey] = ForeignDatabase });

        var exception = Should.Throw<InvalidOperationException>(() => factory.CreateClient());

        exception.Message.ShouldContain(PenninoDatabaseName.RequiredPrefix);
    }

    [TestCase("http://127.0.0.1:5090")]
    [TestCase("http://localhost:5090")]
    [TestCase("http://[::1]:5090")]
    public void The_check_accepts_loopback_bindings(string urls)
    {
        LocalBindingCheck.FindProblems(Configuration(new Dictionary<string, string?> { [LocalBindingCheck.UrlsKey] = urls })).ShouldBeEmpty();
    }

    [Test]
    public void The_check_refuses_a_missing_binding()
    {
        LocalBindingCheck.FindProblems(Configuration([])).ShouldNotBeEmpty();
    }

    private static IConfiguration Configuration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}

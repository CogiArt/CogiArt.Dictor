// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Core;
using Klacks.Common.Api.Mcp;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Presentation.Mcp;
using Klacks.Pennino.Tests.Integration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// A writing MCP call waits 15 s for its job by default, well below the 30 s call deadline of the usual clients (the MCP client of
/// Klacks.Common among them), so a healthy write is never cut off as "outcome unknown"; the setting <c>Mcp:Limits:JobWaitMilliseconds</c>
/// changes it, and a value the library refuses stops the start.
/// </summary>
[TestFixture]
public class McpJobWaitTests
{
    private const int ConfiguredWaitMilliseconds = 9_000;

    private PenninoApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [Test]
    public void The_job_wait_defaults_to_15_seconds()
    {
        _factory = new PenninoApiFactory();

        JobWait(_factory).ShouldBe(McpDefaults.JobWaitMilliseconds);
        McpDefaults.JobWaitMilliseconds.ShouldBe(15_000);
    }

    [Test]
    public void The_configured_job_wait_wins()
    {
        _factory = new PenninoApiFactory(settings: new Dictionary<string, string?>
        {
            [PenninoMcpSetup.JobWaitKey] = ConfiguredWaitMilliseconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
        });

        JobWait(_factory).ShouldBe(ConfiguredWaitMilliseconds);
    }

    [Test]
    public void A_job_wait_of_zero_stops_the_start()
    {
        _factory = new PenninoApiFactory(settings: new Dictionary<string, string?> { [PenninoMcpSetup.JobWaitKey] = "0" });

        Should.Throw<OptionsValidationException>(() => JobWait(_factory)).Message.ShouldContain(KcMcpOptions.InvalidNumberMessage);
    }

    private static int JobWait(PenninoApiFactory factory) =>
        factory.Services.GetRequiredService<IOptions<KlacksCommonOptions>>().Value.Mcp.Limits.JobWaitMilliseconds;
}

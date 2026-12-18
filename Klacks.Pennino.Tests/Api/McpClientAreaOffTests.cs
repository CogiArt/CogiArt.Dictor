// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Core;
using Klacks.Common.Api.McpClient.Remote;
using Klacks.Common.Api.McpClient.Store;
using Klacks.Pennino.Api.Infrastructure.Persistence;
using Klacks.Pennino.Tests.Integration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// Pennino keeps the McpClient area of Klacks.Common off: Pennino is an MCP server for external AI tools and never a client of other
/// MCP servers. The area's code is compiled in with the library (the guards exempt it for that reason), so this pins at runtime that the
/// option stays off, that none of the area's services is registered and that the model has none of its tables.
/// </summary>
[TestFixture]
public class McpClientAreaOffTests
{
    private const string McpClientNamespace = "Klacks.Common.Api.McpClient";

    private PenninoApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [Test]
    public void The_mcp_client_area_is_off_and_registers_nothing()
    {
        _factory = new PenninoApiFactory();
        var services = _factory.Services;
        using var scope = services.CreateScope();

        services.GetRequiredService<IOptions<KlacksCommonOptions>>().Value.McpClient.Enabled.ShouldBeFalse();
        services.GetService<RemoteMcpServerClient>().ShouldBeNull();
        scope.ServiceProvider.GetService<IMcpClientRepository>().ShouldBeNull();
        scope.ServiceProvider.GetRequiredService<PenninoDbContext>().Model.GetEntityTypes()
            .Where(entity => entity.ClrType.Namespace?.StartsWith(McpClientNamespace, StringComparison.Ordinal) == true)
            .ShouldBeEmpty();
    }
}

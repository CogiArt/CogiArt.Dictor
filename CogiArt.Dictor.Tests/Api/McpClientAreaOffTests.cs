// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Core;
using CogiArt.Common.Api.McpClient.Remote;
using CogiArt.Common.Api.McpClient.Store;
using CogiArt.Dictor.Api.Infrastructure.Persistence;
using CogiArt.Dictor.Tests.Integration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// Dictor keeps the McpClient area of CogiArt.Common off: Dictor is an MCP server for external AI tools and never a client of other
/// MCP servers. The area's code is compiled in with the library (the guards exempt it for that reason), so this pins at runtime that the
/// option stays off, that none of the area's services is registered and that the model has none of its tables.
/// </summary>
[TestFixture]
public class McpClientAreaOffTests
{
    private const string McpClientNamespace = "CogiArt.Common.Api.McpClient";

    private DictorApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [Test]
    public void The_mcp_client_area_is_off_and_registers_nothing()
    {
        _factory = new DictorApiFactory();
        var services = _factory.Services;
        using var scope = services.CreateScope();

        services.GetRequiredService<IOptions<CogiArtCommonOptions>>().Value.McpClient.Enabled.ShouldBeFalse();
        services.GetService<RemoteMcpServerClient>().ShouldBeNull();
        scope.ServiceProvider.GetService<IMcpClientRepository>().ShouldBeNull();
        scope.ServiceProvider.GetRequiredService<DictorDbContext>().Model.GetEntityTypes()
            .Where(entity => entity.ClrType.Namespace?.StartsWith(McpClientNamespace, StringComparison.Ordinal) == true)
            .ShouldBeEmpty();
    }
}

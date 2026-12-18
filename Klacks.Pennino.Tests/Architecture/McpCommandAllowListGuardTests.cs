// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Reflection;
using System.Text.RegularExpressions;
using Klacks.Common.Api.Mcp.Guards;
using Klacks.Common.Api.Mcp.Tools;
using Klacks.Pennino.Api.Application.Commands;
using Klacks.Pennino.Api.Application.Mcp;
using Klacks.Pennino.Api.Application.Queries;
using Klacks.Pennino.Api.Infrastructure.Mediator;
using Klacks.Pennino.Tests.Api;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Klacks.Pennino.Tests.Architecture;

/// <summary>
/// An MCP token can never release, file, discard, preview, download, send or change a setting, by construction: the only MCP type that
/// takes the mediator is <see cref="McpDraftGateway"/>, the MCP folders name exactly five request types (create, revise, list orders,
/// read an order, read a draft; every request type of the API is taken by reflection, so a new command is covered at once), the
/// mediator is named only in the gateway's file (a service lookup would bypass the constructor check), the MCP folders name no
/// repository, store, release, filing or preview service except the library's token store (for the origin marker and the token check),
/// the tool catalogue has exactly the five tools, and exactly these five are registered with the MCP area of Klacks.Common (so no tool
/// of the library or another source joins them). Each scan is proven by a bad sample.
/// </summary>
[TestFixture]
public partial class McpCommandAllowListGuardTests
{
    private const string ApplicationMcp = "Application/Mcp/";
    private const string PresentationMcp = "Presentation/Mcp/";
    private const string GatewayFile = ApplicationMcp + "McpDraftGateway.cs";
    private const string McpNamespaceSuffix = ".Mcp";
    private const string TokenStoreInterface = "IMcpTokenRepository";

    private static readonly string[] AllowedRequests =
        [nameof(CreateOrderCommand), nameof(ReviseOrderCommand), nameof(GetOrdersQuery), nameof(GetOrderQuery), nameof(GetDraftQuery)];

    private static readonly string[] ForbiddenServices =
        ["IDraftReleaseService", "IFilingWriter", "IFilingReader", "IFileStore", "DroppedDraftFiles", "IPreviewConverter", "DraftPipeline", "ILlmSettingsRepository", "ILlmProviderFactory"];

    private static readonly string[] Expected = ["create_draft", "revise_draft", "get_writing_result", "list_drafts", "get_draft"];

    [Test]
    public void Only_the_gateway_takes_the_mediator()
    {
        var takers = typeof(McpDraftGateway).Assembly.GetTypes()
            .Where(type => type.Namespace?.EndsWith(McpNamespaceSuffix, StringComparison.Ordinal) == true)
            .Where(type => type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .Any(constructor => constructor.GetParameters().Any(parameter => parameter.ParameterType == typeof(IMediator))))
            .ToList();

        takers.ShouldBe([typeof(McpDraftGateway)]);
    }

    [Test]
    public void The_mcp_folders_name_only_the_five_allowed_requests()
    {
        McpFiles().SelectMany(file => ForbiddenRequestNames(file.Source).Select(name => $"{file.Path}: {name}")).ToList().ShouldBeEmpty();
    }

    [Test]
    public void The_gateway_names_exactly_the_five_allowed_requests()
    {
        var gateway = File.ReadAllText(Path.Combine(RepositoryPaths.ApiRoot(), GatewayFile));

        AllowedRequests.ShouldAllBe(name => Word(name).IsMatch(gateway));
    }

    [Test]
    public void Only_the_gateway_file_names_the_mediator()
    {
        McpFiles()
            .Where(file => file.Path != GatewayFile && Word(nameof(IMediator)).IsMatch(file.Source))
            .Select(file => file.Path)
            .ToList()
            .ShouldBeEmpty();
    }

    [Test]
    public void The_mcp_folders_name_no_repository_store_release_filing_or_preview_service()
    {
        McpFiles()
            .SelectMany(file => Repositories(file.Source).Concat(ForbiddenServices.Where(name => Word(name).IsMatch(file.Source)))
                .Select(name => $"{file.Path}: {name}"))
            .ToList()
            .ShouldBeEmpty();
    }

    [Test]
    public void The_catalogue_has_exactly_the_five_tools()
    {
        McpToolNames.All.ShouldBe(Expected);
        McpToolCatalog.All.Select(tool => tool.Name).ShouldBe(Expected);
    }

    [Test]
    public void Exactly_the_five_tools_are_registered_with_the_library()
    {
        using var factory = new PenninoApiFactory();
        using var scope = factory.Services.CreateScope();

        scope.ServiceProvider.GetServices<IKcMcpTool>().Select(tool => tool.Descriptor.Name).ShouldBe(Expected, ignoreOrder: true);
        McpGuards.ToolViolations(factory.Services).ShouldBeEmpty();
        McpGuards.EndpointViolations(factory.Services, CookieAuthenticationDefaults.AuthenticationScheme).ShouldBeEmpty();
        McpGuards.LogFilterViolations(factory.Services).ShouldBeEmpty();
    }

    [Test]
    public void The_scan_detects_a_release_command_and_a_repository_in_an_mcp_file()
    {
        ForbiddenRequestNames("var command = new ReleaseDraftCommand(id, hash);").ShouldBe(["ReleaseDraftCommand"]);
        ForbiddenRequestNames("mediator.Send(new SaveProfileCommand(a, b, c, d));").ShouldBe(["SaveProfileCommand"]);
        ForbiddenRequestNames("mediator.Send(new GetDraftPreviewQuery(id));").ShouldBe(["GetDraftPreviewQuery"]);
        ForbiddenRequestNames("mediator.Send(new GetDraftQuery(id));").ShouldBeEmpty();
        Repositories("public X(IOrderRepository orders)").ShouldBe(["IOrderRepository"]);
        Repositories("public X(IMcpTokenRepository tokens)").ShouldBeEmpty();
    }

    private static IEnumerable<(string Path, string Source)> McpFiles() =>
        RepositoryPaths.ApiSourceFiles()
            .Select(path => (Path: RepositoryPaths.Relative(path), Source: File.ReadAllText(path)))
            .Where(file => file.Path.StartsWith(ApplicationMcp, StringComparison.Ordinal) || file.Path.StartsWith(PresentationMcp, StringComparison.Ordinal));

    private static IEnumerable<string> ForbiddenRequestNames(string source) =>
        RequestTypeNames().Where(name => !AllowedRequests.Contains(name) && Word(name).IsMatch(source));

    private static IEnumerable<string> Repositories(string source) =>
        RepositoryName().Matches(source).Select(match => match.Value).Where(name => name != TokenStoreInterface).Distinct();

    private static IEnumerable<string> RequestTypeNames() =>
        typeof(McpDraftGateway).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && type.GetInterfaces().Any(IsRequest))
            .Select(type => type.Name)
            .Distinct();

    private static bool IsRequest(Type type) =>
        type == typeof(IRequest) || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IRequest<>));

    private static Regex Word(string name) => new($@"\b{Regex.Escape(name)}\b");

    [GeneratedRegex(@"\bI\w+Repository\b")]
    private static partial Regex RepositoryName();
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using Klacks.Common.Api.Core;
using Klacks.Common.Api.Mcp.Auth;
using Klacks.Common.Api.Mcp.Jobs;
using Klacks.Common.Api.Mcp.Tokens;
using Klacks.Common.Api.Mcp.Tools;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Mcp;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Infrastructure.Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Klacks.Pennino.Tests.Mcp;

/// <summary>
/// The tool call handler on the library's job registry, without a server: a round of a revoked token is answered tokenRevoked without
/// any of its text, the same round with an active token is answered done, and an empty instruction is refused emptyText before a job
/// starts, so it costs no writing budget (one start per hour here).
/// </summary>
[TestFixture]
public class McpToolCallHandlerTests
{
    private const string SecretQuestion = "Secret question of the round";
    private const int KcMcpDefaultStarts = 20;

    private static readonly McpAccessToken Token = new()
    {
        Id = Guid.NewGuid(),
        OwnerId = SingleOwnerId.OwnerId,
        Label = "Claude Code",
        DisplaySuffix = "abcd",
        Scope = McpScopes.OwnOrders,
    };

    private ServiceProvider _services = null!;

    [TearDown]
    public void TearDown() => _services.Dispose();

    [TestCase(true, false)]
    [TestCase(false, true)]
    public async Task A_finished_round_is_answered_only_while_the_token_is_active(bool active, bool refused)
    {
        var handler = Handler(active, startsPerHour: KcMcpDefaultStarts);

        var result = await handler.CreateAsync(Call("Write a letter."), CancellationToken.None);
        var text = result.Data!.ToJsonString();

        result.IsError.ShouldBe(refused);
        if (refused)
        {
            result.Data![McpToolResult.CodeKey]!.GetValue<string>().ShouldBe(ErrorCodes.TokenRevoked);
            text.ShouldNotContain(SecretQuestion);
        }
        else
        {
            text.ShouldContain(SecretQuestion);
        }
    }

    [Test]
    public async Task An_empty_instruction_costs_no_budget()
    {
        var handler = Handler(true, startsPerHour: 1);

        for (var call = 0; call < 3; call++)
        {
            var empty = await handler.CreateAsync(Call("   "), CancellationToken.None);
            empty.Data![McpToolResult.CodeKey]!.GetValue<string>().ShouldBe(ErrorCodes.EmptyText);
        }

        (await handler.CreateAsync(Call("Write a letter."), CancellationToken.None)).IsError.ShouldBeFalse();
        var second = await handler.CreateAsync(Call("Write another letter."), CancellationToken.None);
        second.Data![McpToolResult.CodeKey]!.GetValue<string>().ShouldBe(McpErrorCodes.WriteLimit);
    }

    private McpToolCallHandler Handler(bool active, int startsPerHour)
    {
        var turn = new OrderTurnResponse(Guid.NewGuid(), OrderState.AwaitingAnswer, 1, SecretQuestion, null, []);
        IMcpTokenRepository tokens = new FixedStateTokenRepository(Token, active);
        var options = new KlacksCommonOptions();
        options.Mcp.Limits.JobStartsPerTokenPerHour = startsPerHour;
        _services = new ServiceCollection()
            .AddSingleton<IMediator>(new TurnMediator(turn))
            .AddScoped<McpDraftGateway>()
            .AddSingleton(tokens)
            .AddSingleton<IMcpOwnerGate, AlwaysActiveMcpOwnerGate>()
            .BuildServiceProvider();
        var registry = new McpJobRegistry(
            _services.GetRequiredService<IServiceScopeFactory>(), Options.Create(options), TimeProvider.System, NullLogger<McpJobRegistry>.Instance);
        return new McpToolCallHandler(
            _services.GetRequiredService<McpDraftGateway>(),
            registry,
            new McpRunningJobs(registry),
            new McpToolOrigins(tokens),
            new ToolOriginCheck(tokens, TimeProvider.System));
    }

    private static McpToolCall Call(string instruction) =>
        new(
            new McpCaller(Token.Id, Token.OwnerId, Token.Scope),
            new Dictionary<string, JsonElement> { [McpToolCatalog.InstructionArgument] = JsonSerializer.SerializeToElement(instruction) });
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Mcp;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Infrastructure.Mediator;
using Klacks.Pennino.Tests.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Klacks.Pennino.Tests.Mcp;

/// <summary>
/// The tool call handler without a server: a round that finished after its token was revoked is answered tokenRevoked without any of
/// its text (the check right before the answer), the same round with an active token is answered done, and an empty instruction is
/// refused emptyText before a job starts, so it costs no writing budget.
/// </summary>
[TestFixture]
public class McpToolCallHandlerTests
{
    private const string SecretQuestion = "Secret question of the round";

    private static readonly Guid TokenId = Guid.NewGuid();

    private ServiceProvider _services = null!;

    [SetUp]
    public void SetUp()
    {
        var turn = new OrderTurnResponse(Guid.NewGuid(), OrderState.AwaitingAnswer, 1, SecretQuestion, null, []);
        _services = new ServiceCollection()
            .AddSingleton<IMediator>(new TurnMediator(turn))
            .AddScoped<McpDraftGateway>()
            .BuildServiceProvider();
    }

    [TearDown]
    public void TearDown() => _services.Dispose();

    [TestCase(true, false)]
    [TestCase(false, true)]
    public async Task A_finished_round_is_answered_only_while_the_token_is_active(bool active, bool refused)
    {
        var handler = Handler(active, McpWritingLimits.Default with { Wait = TimeSpan.FromSeconds(5) });

        var result = await handler.CallAsync(Caller(), McpToolNames.CreateDraft, Arguments("Write a letter."), CancellationToken.None);

        result!.IsError.ShouldBe(refused);
        if (refused)
        {
            JsonDocument.Parse(result.Text).RootElement.GetProperty("code").GetString().ShouldBe(ErrorCodes.TokenRevoked);
            result.Text.ShouldNotContain(SecretQuestion);
        }
        else
        {
            result.Text.ShouldContain(SecretQuestion);
        }
    }

    [Test]
    public async Task An_empty_instruction_costs_no_budget()
    {
        var limits = McpWritingLimits.Default with { Wait = TimeSpan.FromSeconds(5), CallsPerWindow = 1 };
        var handler = Handler(true, limits);

        for (var call = 0; call < 3; call++)
        {
            var empty = await handler.CallAsync(Caller(), McpToolNames.CreateDraft, Arguments("   "), CancellationToken.None);
            JsonDocument.Parse(empty!.Text).RootElement.GetProperty("code").GetString().ShouldBe(ErrorCodes.EmptyText);
        }

        (await handler.CallAsync(Caller(), McpToolNames.CreateDraft, Arguments("Write a letter."), CancellationToken.None))!.IsError.ShouldBeFalse();
    }

    private McpToolCallHandler Handler(bool active, McpWritingLimits limits)
    {
        var clock = new ManualClock();
        var jobs = new McpWritingJobs(
            _services.GetRequiredService<IServiceScopeFactory>(),
            new McpWriteBudget(limits, clock),
            limits,
            clock,
            new StoppableLifetime(),
            NullLogger<McpWritingJobs>.Instance);
        IMcpTokenRepository tokens = new FixedStateTokenRepository(active);
        return new McpToolCallHandler(_services.GetRequiredService<McpDraftGateway>(), jobs, new ToolOriginCheck(tokens, clock));
    }

    private static McpCaller Caller() => new(TokenId, McpVisibility.OwnOrders, new ToolOrigin(TokenId, "Claude Code", "abcd"));

    private static Dictionary<string, JsonElement> Arguments(string instruction) =>
        new() { [McpToolCatalog.InstructionArgument] = JsonSerializer.SerializeToElement(instruction) };
}

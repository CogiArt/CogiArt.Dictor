// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json.Nodes;
using Klacks.Common.Api.Core;
using Klacks.Common.Api.Mcp.Auth;
using Klacks.Common.Api.Mcp.Jobs;
using Klacks.Common.Api.Mcp.Tools;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Mcp;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Constants;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Klacks.Pennino.Tests.Mcp;

/// <summary>
/// Pennino's small MCP parts without a server: the order filter fails closed for a missing or unknown scope, a job result this side
/// did not write decodes as the refusal failed, and a remembered job counts as running only while the registry still runs it.
/// </summary>
[TestFixture]
public class McpJobPartsTests
{
    private static readonly Guid TokenId = Guid.NewGuid();

    [TestCase(null)]
    [TestCase("")]
    [TestCase("ALL-ORDERS")]
    [TestCase("anything")]
    [TestCase(McpScopes.OwnOrders)]
    public void Every_scope_but_all_orders_sees_only_the_token_s_orders(string? scope) =>
        McpOrderVisibility.CreatedViaFilter(new McpCaller(TokenId, SingleOwnerId.OwnerId, scope)).ShouldBe(TokenId);

    [Test]
    public void All_orders_sees_every_order() =>
        McpOrderVisibility.CreatedViaFilter(new McpCaller(TokenId, SingleOwnerId.OwnerId, McpScopes.AllOrders)).ShouldBeNull();

    [Test]
    public void A_result_this_side_did_not_write_is_the_refusal_failed()
    {
        foreach (var result in new JsonNode?[] { null, new JsonObject(), new JsonObject { ["done"] = "text" }, new JsonArray() })
        {
            var answer = McpJobAnswer.Decode(result);
            answer.IsError.ShouldBeTrue();
            answer.Data![McpToolResult.CodeKey]!.GetValue<string>().ShouldBe(McpErrorCodes.Failed);
        }
    }

    [Test]
    public void A_refused_round_decodes_as_its_refusal()
    {
        var answer = McpJobAnswer.Decode(McpJobAnswer.Encode(Outcome<OrderTurnResponse>.Fail(ErrorCodes.NotFound)));

        answer.IsError.ShouldBeTrue();
        answer.Data![McpToolResult.CodeKey]!.GetValue<string>().ShouldBe(ErrorCodes.NotFound);
    }

    [Test]
    public async Task A_remembered_job_counts_only_while_it_runs()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var registry = new McpJobRegistry(
            services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new KlacksCommonOptions()),
            TimeProvider.System,
            NullLogger<McpJobRegistry>.Instance);
        var running = new McpRunningJobs(registry);
        var release = new TaskCompletionSource<JsonNode?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var start = registry.TryStart(new McpCaller(TokenId, SingleOwnerId.OwnerId, McpScopes.OwnOrders), (_, _) => release.Task);
        var jobId = start.JobId!.Value;

        running.RunningOf(TokenId).ShouldBeNull();
        running.Remember(TokenId, jobId);
        running.RunningOf(TokenId).ShouldBe(jobId);
        running.RunningOf(Guid.NewGuid()).ShouldBeNull();

        release.SetResult(new JsonObject());
        (await registry.WaitAsync(jobId, TokenId, CancellationToken.None))!.State.ShouldNotBe(McpJobState.Running);
        running.RunningOf(TokenId).ShouldBeNull();
    }
}

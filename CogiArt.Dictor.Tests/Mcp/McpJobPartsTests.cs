// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json.Nodes;
using CogiArt.Common.Api.Core;
using CogiArt.Common.Api.Mcp.Auth;
using CogiArt.Common.Api.Mcp.Tools;
using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Mcp;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Constants;
using Shouldly;

namespace CogiArt.Dictor.Tests.Mcp;

/// <summary>
/// Dictor's small MCP parts without a server: the order filter fails closed for a missing or unknown scope, a job result this side
/// did not write decodes as the refusal failed.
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
}

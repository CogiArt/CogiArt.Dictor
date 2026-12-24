// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Commands;
using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Infrastructure.Mediator;
using CogiArt.Dictor.Tests.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// The promise of docs/api.md to callers of the writing tools: a refusal with one of the listed codes has stored no order, message or
/// draft. The list in the document is the one below, and the refusals that need no model are tried against the database.
/// </summary>
[TestFixture]
public class McpStoredNothingApiTests
{
    private static readonly string[] Promised =
    [
        ErrorCodes.EmptyText, ErrorCodes.NotFound, ErrorCodes.OrderReleased, ErrorCodes.ForeignOrder, ErrorCodes.InsertedValues,
        ErrorCodes.NoModel, ErrorCodes.ModelFailed, ErrorCodes.RoundConflict,
    ];

    private DictorApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [Test]
    public void The_document_promises_exactly_these_codes()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "CogiArt.Dictor.slnx")))
        {
            folder = folder.Parent;
        }

        var text = File.ReadAllText(Path.Combine(folder.ShouldNotBeNull().FullName, "docs", "api.md"));
        var paragraph = text[text.IndexOf("**Stored nothing", StringComparison.Ordinal)..];
        var list = paragraph[paragraph.IndexOf(':', StringComparison.Ordinal)..paragraph.IndexOf("No promise", StringComparison.Ordinal)];

        list.Split('`').Where((_, index) => index % 2 == 1).ShouldBe(Promised, ignoreOrder: true);
    }

    [Test]
    public async Task A_refused_round_stores_no_order_message_or_draft()
    {
        _factory = new DictorApiFactory(services: OrderApi.Preview(new StubPreviewConverter()));
        var owner = await _factory.CreateSignedInClientAsync();
        var open = (await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(owner, "Offen."))).GetProperty("orderId").GetString()!;
        var turn = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(owner, "Freigegeben."));
        var released = turn.GetProperty("draft").GetProperty("id").GetString()!;
        var draft = await OrderApi.GetJsonAsync(owner, OrderApi.DraftsPath + released);
        (await OrderApi.ReleaseAsync(owner, released, draft.Text("sha256"))).IsSuccessStatusCode.ShouldBeTrue();
        var releasedOrder = Guid.Parse(turn.GetProperty("orderId").GetString()!);
        var openOrder = Guid.Parse(open);
        var tool = new ToolOrigin(Guid.NewGuid(), "Ratio", "abcd");
        var before = await RowsAsync();

        await RefusedAsync(new ReviseOrderCommand(Guid.NewGuid(), "Neu.", []), ErrorCodes.NotFound);
        await RefusedAsync(new ReviseOrderCommand(releasedOrder, "Neu.", []), ErrorCodes.OrderReleased);
        await RefusedAsync(new ReviseOrderCommand(openOrder, "  ", []), ErrorCodes.EmptyText);
        await RefusedAsync(new ReviseOrderCommand(openOrder, "Neu.", [], tool), ErrorCodes.ForeignOrder);
        await RefusedAsync(new CreateOrderCommand("  ", true, OrderApi.TemplateKey, [], tool), ErrorCodes.EmptyText);
        await RefusedAsync(new CreateOrderCommand("Ein Brief.", false, OrderApi.TemplateKey, [], tool), ErrorCodes.NoModel);
        (await RowsAsync()).ShouldBe(before);

        await using (var context = TestDatabase.CreateContext())
        {
            await context.Drafts.Where(item => item.OrderId == openOrder)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.InsertedValues, true));
        }

        var orderId = (await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(owner, "Danach."))).GetProperty("orderId").GetString();
        orderId.ShouldNotBeNull();
        before = await RowsAsync();
        using var scope = _factory.Services.CreateScope();
        var refused = await scope.ServiceProvider.GetRequiredService<IMediator>()
            .Send(new ReviseOrderCommand(openOrder, "Neu.", [], tool));

        refused.Succeeded.ShouldBeFalse();
        (await RowsAsync()).ShouldBe(before);
    }

    private async Task RefusedAsync(IRequest<Outcome<OrderTurnResponse>> command, string code)
    {
        using var scope = _factory!.Services.CreateScope();

        var refused = await scope.ServiceProvider.GetRequiredService<IMediator>().Send(command);

        refused.ErrorCode.ShouldBe(code);
    }

    private static async Task<(int Orders, int Messages, int Drafts)> RowsAsync()
    {
        await using var context = TestDatabase.CreateContext();
        return (await context.Orders.CountAsync(), await context.OrderMessages.CountAsync(), await context.Drafts.CountAsync());
    }
}

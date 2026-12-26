// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Text.Json;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Tests.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// The conversation of an order is gone five days after its last message; drafts, the filed document and the title stay, a draft
/// that still awaits release keeps everything, an order without any draft goes entirely, and the owner deletes at once.
/// </summary>
[TestFixture]
public class ConversationExpiryApiTests
{
    private const string OrdersPath = "/api/orders/";

    private DictorApiFactory _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _factory = new DictorApiFactory(services: OrderApi.Preview(new StubPreviewConverter()));
        _client = await _factory.CreateSignedInClientAsync();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [TestCase(4 * 24 + 23, 1)]
    [TestCase(5 * 24, 0)]
    public async Task The_texts_of_a_released_order_are_gone_five_days_after_the_last_one(int hours, int left)
    {
        var draft = await OrderApi.CreateDraftAsync(_client);
        (await OrderApi.ReleaseAsync(_client, draft.Id(), draft.Text("sha256"))).StatusCode.ShouldBe(HttpStatusCode.OK);
        var orderId = await AgeAsync(hours);

        await ExpireAsync();

        var order = await OrderApi.GetJsonAsync(_client, OrdersPath + orderId);
        order.GetProperty("messages").GetArrayLength().ShouldBe(left);
        order.GetProperty("drafts").GetArrayLength().ShouldBe(1);
        await using var context = TestDatabase.CreateContext();
        (await context.Filings.CountAsync()).ShouldBe(1);
    }

    [Test]
    public async Task A_draft_that_awaits_release_keeps_the_conversation_however_old()
    {
        await OrderApi.CreateDraftAsync(_client);
        var orderId = await AgeAsync(90 * 24);

        await ExpireAsync();

        (await OrderApi.GetJsonAsync(_client, OrdersPath + orderId)).GetProperty("messages").GetArrayLength().ShouldBe(1);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task An_unanswered_question_of_Dictor_keeps_the_conversation_and_the_order_however_old(bool withoutDraft)
    {
        await OrderApi.CreateDraftAsync(_client);
        var orderId = await AgeAsync(90 * 24);
        await using (var context = TestDatabase.CreateContext())
        {
            if (withoutDraft)
            {
                await context.DraftFiles.ExecuteDeleteAsync();
                await context.Drafts.ExecuteDeleteAsync();
            }
            else
            {
                await context.Drafts.ExecuteUpdateAsync(setters => setters.SetProperty(draft => draft.State, DraftState.Superseded));
            }

            await context.Orders.ExecuteUpdateAsync(setters => setters.SetProperty(order => order.State, OrderState.AwaitingAnswer));
        }

        await ExpireAsync();

        (await OrderApi.GetJsonAsync(_client, OrdersPath + orderId)).GetProperty("messages").GetArrayLength().ShouldBe(1);
    }

    [Test]
    public async Task A_message_that_came_after_the_order_was_chosen_keeps_the_conversation()
    {
        var draft = await OrderApi.CreateDraftAsync(_client);
        (await OrderApi.ReleaseAsync(_client, draft.Id(), draft.Text("sha256"))).StatusCode.ShouldBe(HttpStatusCode.OK);
        var orderId = await AgeAsync(0);

        await using var scope = _factory.Services.CreateAsyncScope();
        var deleted = await scope.ServiceProvider.GetRequiredService<IConversationExpiry>().DeleteIfExpiredAsync(orderId, CancellationToken.None);

        deleted.ShouldBeFalse();
        (await OrderApi.GetJsonAsync(_client, OrdersPath + orderId)).GetProperty("messages").GetArrayLength().ShouldBe(1);
    }

    [Test]
    public async Task An_old_order_without_any_draft_is_removed_entirely()
    {
        await OrderApi.CreateDraftAsync(_client);
        var orderId = await AgeAsync(6 * 24);
        await using (var context = TestDatabase.CreateContext())
        {
            await context.DraftFiles.ExecuteDeleteAsync();
            await context.Drafts.ExecuteDeleteAsync();
        }

        await ExpireAsync();

        (await _client.GetAsync(OrdersPath + orderId)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task The_owner_deletes_a_conversation_at_once_and_the_draft_stays()
    {
        var draft = await OrderApi.CreateDraftAsync(_client);
        var orderId = await AgeAsync(0);

        (await _client.DeleteAsync($"{OrdersPath}{orderId}/conversation")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var order = await OrderApi.GetJsonAsync(_client, OrdersPath + orderId);
        order.GetProperty("messages").GetArrayLength().ShouldBe(0);
        order.GetProperty("drafts")[0].GetProperty("id").ToString().ShouldBe($"{draft.Id()}");
        (await _client.DeleteAsync($"{OrdersPath}{Guid.NewGuid()}/conversation")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task Nothing_is_deleted_without_a_session()
    {
        using var stranger = _factory.CreateClient();

        (await stranger.DeleteAsync($"{OrdersPath}{Guid.NewGuid()}/conversation")).StatusCode
            .ShouldBeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
    }

    /// <summary>Makes every message of the one order this old and returns the order's id.</summary>
    private static async Task<Guid> AgeAsync(int hours)
    {
        await using var context = TestDatabase.CreateContext();
        var then = DateTime.UtcNow.AddHours(-hours);
        await context.OrderMessages.ExecuteUpdateAsync(setters => setters.SetProperty(message => message.CreatedUtc, then));
        return await context.Orders.Select(order => order.Id).SingleAsync();
    }

    private async Task ExpireAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IConversationExpiry>().DeleteExpiredAsync(CancellationToken.None);
    }
}

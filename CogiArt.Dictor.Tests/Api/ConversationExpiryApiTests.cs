// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Text.Json;
using CogiArt.Common.Api.Core;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Models.Orders;
using CogiArt.Dictor.Api.Infrastructure.Persistence;
using CogiArt.Dictor.Api.Infrastructure.Repositories;
using CogiArt.Dictor.Tests.Documents;
using CogiArt.Dictor.Tests.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// The conversation of an order is gone the chosen number of days after its last message (here 5, unless a test says otherwise); drafts, the filed document and the title stay, a draft
/// that still awaits release keeps everything, an order without any draft goes entirely, and the owner deletes at once.
/// </summary>
[TestFixture]
public class ConversationExpiryApiTests
{
    private const string OrdersPath = "/api/orders/";
    private const int Days = 5;
    private const int LongestDays = 365;
    private const int HoursPerDay = 24;
    private const string AttachmentKey = "0123456789abcdef0123456789abcdef.md";

    private static readonly DateTime Now = new(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

    private readonly FixedConversationRetention _retention = new(Days);

    private DictorApiFactory _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _retention.Days = Days;
        _factory = new DictorApiFactory(services: services =>
        {
            OrderApi.Preview(new StubPreviewConverter())(services);
            services.RemoveAll<IConversationRetention>();
            services.AddSingleton<IConversationRetention>(_retention);
        });
        _client = await _factory.CreateSignedInClientAsync();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [TestCase(Days * HoursPerDay - 1, 1)]
    [TestCase(Days * HoursPerDay, 0)]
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

    [TestCase(Days)]
    [TestCase(LongestDays)]
    public async Task A_conversation_is_gone_exactly_at_the_end_of_the_chosen_days(int days)
    {
        _retention.Days = days;
        var orderId = await ReleasedOrderAsync();
        var atTheCutoff = Now.AddDays(-days);

        await SetMessageTimeAsync(atTheCutoff.AddMilliseconds(1));
        await ExpireAtAsync(_retention);
        (await MessageCountAsync(orderId)).ShouldBe(1);

        await SetMessageTimeAsync(atTheCutoff);
        await ExpireAtAsync(_retention);
        (await MessageCountAsync(orderId)).ShouldBe(0);
    }

    [Test]
    public async Task An_unknown_retention_deletes_nothing_and_keeps_the_files()
    {
        var orderId = await OrderWithAttachmentAsync();
        _retention.Days = null;
        await using var scope = _factory.Services.CreateAsyncScope();
        var expiry = scope.ServiceProvider.GetRequiredService<IConversationExpiry>();

        var looked = await expiry.DeleteExpiredAsync(CancellationToken.None);
        var deleted = await expiry.DeleteIfExpiredAsync(orderId, CancellationToken.None);

        await ShouldStillHoldConversationAndFileAsync();
        looked.ShouldBeFalse();
        deleted.ShouldBeFalse();

        _retention.Days = Days;
        await ExpireAtAsync(_retention);

        (await MessageCountAsync(orderId)).ShouldBe(0);
        Directory.GetFiles(_factory.FilesRoot).Select(Path.GetFileName).ShouldNotContain(AttachmentKey);
    }

    [TestCase(LongestDays)]
    [TestCase(null)]
    public async Task A_longer_or_unknown_value_between_listing_and_deleting_keeps_the_conversation(int? later)
    {
        await OrderWithAttachmentAsync();
        var changing = new ChangingConversationRetention(Days, later);

        await ExpireAtAsync(changing);

        await ShouldStillHoldConversationAndFileAsync();
        changing.FreshAsks.ShouldBe(2);
    }

    [Test]
    public async Task The_owner_deletes_even_while_the_retention_is_unknown()
    {
        var orderId = await ReleasedOrderAsync();
        _retention.Days = null;

        (await _client.DeleteAsync($"{OrdersPath}{orderId}/conversation")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await MessageCountAsync(orderId)).ShouldBe(0);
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

    private async Task<Guid> ReleasedOrderAsync()
    {
        var draft = await OrderApi.CreateDraftAsync(_client);
        (await OrderApi.ReleaseAsync(_client, draft.Id(), draft.Text("sha256"))).StatusCode.ShouldBe(HttpStatusCode.OK);
        return await AgeAsync(0);
    }

    /// <summary>A released order, old enough for 5 days, with one attached file on disk.</summary>
    private async Task<Guid> OrderWithAttachmentAsync()
    {
        var orderId = await ReleasedOrderAsync();
        Directory.CreateDirectory(_factory.FilesRoot);
        await File.WriteAllTextAsync(Path.Combine(_factory.FilesRoot, AttachmentKey), "attached");
        await using var context = TestDatabase.CreateContext();
        context.OrderAttachments.Add(new OrderAttachment
        {
            OrderId = orderId,
            Round = 1,
            FileName = AttachmentKey,
            Text = "attached",
            StorageKey = AttachmentKey,
        });
        await context.SaveChangesAsync();
        await SetMessageTimeAsync(Now.AddDays(-Days - 1));
        return orderId;
    }

    private async Task ShouldStillHoldConversationAndFileAsync()
    {
        await using var context = TestDatabase.CreateContext();
        (await context.OrderMessages.CountAsync()).ShouldBe(1);
        var attachment = await context.OrderAttachments.SingleAsync();
        File.Exists(Path.Combine(_factory.FilesRoot, attachment.StorageKey)).ShouldBeTrue();
    }

    private static async Task SetMessageTimeAsync(DateTime createdUtc)
    {
        await using var context = TestDatabase.CreateContext();
        await context.OrderMessages.ExecuteUpdateAsync(setters => setters.SetProperty(message => message.CreatedUtc, createdUtc));
    }

    private static async Task<int> MessageCountAsync(Guid orderId)
    {
        await using var context = TestDatabase.CreateContext();
        return await context.OrderMessages.CountAsync(message => message.OrderId == orderId);
    }

    /// <summary>A run at the fixed moment <see cref="Now"/>.</summary>
    private async Task ExpireAtAsync(IConversationRetention retention)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var expiry = new ConversationExpiry(
            scope.ServiceProvider.GetRequiredService<DictorDbContext>(),
            scope.ServiceProvider.GetRequiredService<IFileStore>(),
            new FixedTimeProvider(Now, TimeSpan.Zero),
            retention);
        await expiry.DeleteExpiredAsync(CancellationToken.None);
    }

    private async Task ExpireAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IConversationExpiry>().DeleteExpiredAsync(CancellationToken.None);
    }
}

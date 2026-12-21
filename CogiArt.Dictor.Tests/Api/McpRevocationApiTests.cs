// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Text.Json;
using CogiArt.Common.Api.Llm.Providers;
using CogiArt.Common.Api.Core;
using CogiArt.Common.Api.Mcp.Tokens;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Mcp;
using CogiArt.Dictor.Tests.Integration;
using CogiArt.Dictor.Tests.Llm;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// A revocation stops what its token started, layer by layer: the owner's revocation cancels the running job, the waiting call answers
/// tokenRevoked without draft text, nothing is stored and the next call is 401; and a round that got past the cancellation (a revocation
/// that reached the database only) is still refused by the token check right before the save, for a new order and for a revision,
/// which leaves the draft awaiting release and every file on disk as they were; a revocation during the preview step deletes the
/// document file the step had already stored.
/// </summary>
[TestFixture]
public class McpRevocationApiTests
{
    private static readonly TimeSpan LongWait = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(15);

    private DictorApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [Test]
    public async Task A_revocation_cancels_the_running_create_and_the_waiting_call_gets_no_draft()
    {
        var provider = new GatedLlmProvider(PlanAnswers.Letter, honourCancellation: true);
        provider.Hold();
        var owner = await StartAsync(provider, LongWait);
        var (id, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);

        var call = McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(("instruction", "Kündige meine Wohnung.")));
        await provider.Started.WaitAsync(TestTimeout);
        (await owner.DeleteAsync($"{McpApi.TokensPath}/{id}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var (isError, answer) = await call.WaitAsync(TestTimeout);

        isError.ShouldBeTrue();
        answer.GetProperty("code").GetString().ShouldBe("tokenRevoked");
        answer.GetRawText().ShouldNotContain("draft");
        provider.Cancelled.ShouldBeTrue();
        (await OrderApi.GetJsonAsync(owner, OrderApi.OrdersPath)).GetArrayLength().ShouldBe(0);
        using var tool = _factory!.CreateClient();
        (await tool.SendAsync(McpApi.RawPost(key, McpApi.ListBody))).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task A_round_past_the_cancellation_is_not_saved_after_a_revocation_and_the_pending_draft_stays()
    {
        var provider = new GatedLlmProvider(PlanAnswers.Letter, honourCancellation: false);
        var owner = await StartAsync(provider, LongWait);
        var (id, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);
        var (_, created) = await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(("instruction", "Schreib einen Brief.")));
        var turn = created.GetProperty("turn");
        var orderId = turn.GetProperty("orderId").GetString()!;
        var draftId = turn.GetProperty("draft").GetProperty("draftId").GetString()!;
        var filesBefore = FileCount();
        filesBefore.ShouldBeGreaterThan(0);

        provider.Hold();
        var call = McpApi.CallAsync(client, McpToolNames.ReviseDraft, Args(("orderId", orderId), ("instruction", "Kürzer.")));
        await provider.Started.WaitAsync(TestTimeout);
        await RevokeInDatabaseOnlyAsync(Guid.Parse(id));
        provider.Release();
        var (isError, answer) = await call.WaitAsync(TestTimeout);

        isError.ShouldBeTrue();
        answer.GetProperty("code").GetString().ShouldBe("tokenRevoked");
        var detail = await OrderApi.GetJsonAsync(owner, $"{OrderApi.OrdersPath}/{orderId}");
        detail.GetProperty("currentRound").GetInt32().ShouldBe(1);
        var drafts = detail.GetProperty("drafts");
        drafts.GetArrayLength().ShouldBe(1);
        drafts[0].GetProperty("id").GetString().ShouldBe(draftId);
        drafts[0].GetProperty("state").GetString().ShouldBe("AwaitingRelease");
        FileCount().ShouldBe(filesBefore);
    }

    [Test]
    public async Task A_create_past_the_cancellation_is_not_saved_after_a_revocation()
    {
        var provider = new GatedLlmProvider(PlanAnswers.Letter, honourCancellation: false);
        provider.Hold();
        var owner = await StartAsync(provider, LongWait);
        var (id, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);

        var call = McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(("instruction", "Schreib einen Brief.")));
        await provider.Started.WaitAsync(TestTimeout);
        await RevokeInDatabaseOnlyAsync(Guid.Parse(id));
        provider.Release();
        var (isError, answer) = await call.WaitAsync(TestTimeout);

        isError.ShouldBeTrue();
        answer.GetProperty("code").GetString().ShouldBe("tokenRevoked");
        provider.Cancelled.ShouldBeFalse();
        (await OrderApi.GetJsonAsync(owner, OrderApi.OrdersPath)).GetArrayLength().ShouldBe(0);
        FileCount().ShouldBe(0);
    }

    [Test]
    public async Task A_revocation_during_the_preview_deletes_the_stored_document()
    {
        var preview = new HangingPreviewConverter();
        var owner = await StartAsync(new GatedLlmProvider(PlanAnswers.Letter, honourCancellation: true), LongWait, preview);
        var (id, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);

        var call = McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(("instruction", "Schreib einen Brief.")));
        await preview.Started.WaitAsync(TestTimeout);
        FileCount().ShouldBe(1);
        (await owner.DeleteAsync($"{McpApi.TokensPath}/{id}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var (isError, answer) = await call.WaitAsync(TestTimeout);

        isError.ShouldBeTrue();
        answer.GetProperty("code").GetString().ShouldBe("tokenRevoked");
        (await OrderApi.GetJsonAsync(owner, OrderApi.OrdersPath)).GetArrayLength().ShouldBe(0);
        FileCount().ShouldBe(0);
    }

    private async Task RevokeInDatabaseOnlyAsync(Guid tokenId)
    {
        await using var scope = _factory!.Services.CreateAsyncScope();
        (await scope.ServiceProvider.GetRequiredService<IMcpTokenRepository>().RevokeAsync(tokenId, _ => true, DateTime.UtcNow, CancellationToken.None))
            .ShouldBeTrue();
    }

    private int FileCount() =>
        Directory.Exists(_factory!.FilesRoot) ? Directory.GetFiles(_factory.FilesRoot, "*", SearchOption.AllDirectories).Length : 0;

    private static Dictionary<string, object?> Args(params (string Name, object? Value)[] values) =>
        values.ToDictionary(value => value.Name, value => value.Value);

    private async Task<HttpClient> StartAsync(ILLMProvider provider, TimeSpan wait, IPreviewConverter? preview = null)
    {
        _factory = new DictorApiFactory(services: services =>
        {
            OrderApi.Preview(preview ?? new StubPreviewConverter())(services);
            services.Configure<CogiArtCommonOptions>(options => options.Mcp.Limits.JobWaitMilliseconds = (int)wait.TotalMilliseconds);
            services.RemoveAll<ILlmProviderFactory>();
            services.AddSingleton<ILlmProviderFactory>(new FakeLlmProviderFactory(provider));
        });
        return await _factory.CreateSignedInClientAsync();
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Klacks.Common.Api.Core;
using Klacks.Common.Api.Llm.Providers;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Application.Mcp;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Infrastructure.Persistence;
using Klacks.Pennino.Tests.Integration;
using Klacks.Pennino.Tests.Llm;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// The rule "insert names last" against the test database with a scripted model: a fill marks the draft insertedValues; get_draft and
/// list_drafts then answer only metadata, the mark and the fixed notice, and the real value appears nowhere in their raw answers (not in
/// the draft, the order's subject or a later question of Pennino); a revision over MCP of such an order is refused with a fixed reason
/// before the model is called (also when the filled draft was discarded); a fill while a tool round still writes wins: the round ends in
/// roundConflict and the filled draft stays with its files; the owner's revision of a model order needs the consent, then the new draft
/// keeps the mark; a verbatim order needs no consent; a token may start 10 writing jobs per hour; the model of the database has no change
/// without a migration.
/// </summary>
[TestFixture]
public class InsertedValuesApiTests
{
    private const string LetterWithPlaceholder =
        """{"action":"draft","templateKey":"letter","language":"de","fields":{"recipient":"NAME-0001\nSeestrasse 5\n8002 Zürich","subject":"Termin mit NAME-0001","salutation":"Guten Tag","closing":"Freundliche Grüsse"},"body":"Der Termin mit NAME-0001 steht."}""";

    private const string QuestionWithName = """{"action":"question","question":"Soll Anna Einsetzwert auch die Kopie bekommen?"}""";
    private const string RealName = "Anna Einsetzwert";
    private const string ReviseText = "Bitte kürzer.";
    private const int ShortWaitMilliseconds = 1000;
    private const int PollAttempts = 20;

    private PenninoApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [Test]
    public async Task A_filled_draft_is_shown_over_mcp_without_any_content_only_with_the_mark_and_the_notice()
    {
        var provider = new ScriptedLlmProvider(LetterWithPlaceholder);
        var owner = await StartAsync(provider);
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);
        var orderId = await CreateModelOrderAsync(client);

        var (_, before) = await McpApi.CallAsync(client, McpToolNames.GetDraft, Args(("orderId", orderId)));
        var filled = await FillAsync(owner, orderId);
        var (isError, after) = await McpApi.CallAsync(client, McpToolNames.GetDraft, Args(("orderId", orderId)));
        var (_, byId) = await McpApi.CallAsync(client, McpToolNames.GetDraft, Args(("orderId", orderId), ("draftId", filled.Id())));
        var (_, listed) = await McpApi.CallAsync(client, McpToolNames.ListDrafts, Args(("state", "all")));

        before.GetProperty("draft").GetProperty("insertedValues").GetBoolean().ShouldBeFalse();
        before.GetProperty("draft").GetProperty("body").GetString()!.ShouldContain("NAME-0001");
        filled.GetProperty("insertedValues").GetBoolean().ShouldBeTrue();
        isError.ShouldBeFalse(after.ToString());
        var draft = after.GetProperty("draft");
        draft.GetProperty("insertedValues").GetBoolean().ShouldBeTrue();
        draft.GetProperty("notice").GetString().ShouldBe(McpServerTexts.InsertedValuesNotice);
        foreach (var name in new[] { "body", "fields", "subject", "truncated" })
        {
            ShouldBeLeftOut(draft, name);
        }

        after.GetProperty("insertedValues").GetBoolean().ShouldBeTrue();
        ShouldBeLeftOut(after, "subject");
        listed[0].GetProperty("insertedValues").GetBoolean().ShouldBeTrue();
        listed[0].GetProperty("latestDraft").GetProperty("insertedValues").GetBoolean().ShouldBeTrue();
        ShouldBeLeftOut(listed[0], "subject");
        foreach (var answer in new[] { after, byId, listed })
        {
            answer.GetRawText().ShouldNotContain(RealName);
            answer.GetRawText().ShouldNotContain("Einsetzwert");
        }

        var ownersDraft = await OrderApi.GetJsonAsync(owner, OrderApi.DraftsPath + filled.Id());
        ownersDraft.GetProperty("insertedValues").GetBoolean().ShouldBeTrue();
        ownersDraft.GetProperty("body").GetString()!.ShouldContain(RealName);
        (await OrderApi.GetJsonAsync(owner, $"{OrderApi.OrdersPath}/{orderId}")).GetProperty("subject").GetString().ShouldContain(RealName);
    }

    [Test]
    public async Task A_question_of_pennino_after_a_confirmed_revision_with_values_is_left_out_over_mcp()
    {
        var provider = new ScriptedLlmProvider(LetterWithPlaceholder, QuestionWithName);
        var owner = await StartAsync(provider);
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);
        var orderId = await CreateModelOrderAsync(client);
        await FillAsync(owner, orderId);
        var asked = await OrderApi.TurnAsync(
            await owner.PostAsJsonAsync($"{OrderApi.OrdersPath}/{orderId}/messages", new { text = ReviseText, confirmInsertedValues = true }));

        var (_, read) = await McpApi.CallAsync(client, McpToolNames.GetDraft, Args(("orderId", orderId)));
        var (_, listed) = await McpApi.CallAsync(client, McpToolNames.ListDrafts);

        asked.GetProperty("question").GetString()!.ShouldContain(RealName);
        var pennino = read.GetProperty("messages").EnumerateArray().Single(message => message.GetProperty("author").GetString() == "Pennino");
        pennino.GetProperty("insertedValues").GetBoolean().ShouldBeTrue();
        ShouldBeLeftOut(pennino, "text");
        ShouldBeLeftOut(listed[0], "pendingQuestion");
        read.GetRawText().ShouldNotContain("Einsetzwert");
        listed.GetRawText().ShouldNotContain("Einsetzwert");
    }

    [Test]
    public async Task The_owners_later_verbatim_text_with_the_real_value_is_left_out_over_mcp()
    {
        var owner = await StartAsync(null);
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);
        var (_, created) = await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(
            ("instruction", "Notiz für NAME-0001"), ("template", "note"), ("verbatim", true)));
        var orderId = created.GetProperty("turn").GetProperty("orderId").GetString()!;
        await FillAsync(owner, orderId);
        await OrderApi.TurnAsync(await OrderApi.PostMessageAsync(owner, orderId, $"Notiz für {RealName}, neu"));

        var (_, read) = await McpApi.CallAsync(client, McpToolNames.GetDraft, Args(("orderId", orderId)));

        var messages = read.GetProperty("messages").EnumerateArray().ToList();
        messages.Count.ShouldBe(2);
        messages[0].GetProperty("text").GetString().ShouldBe("Notiz für NAME-0001");
        messages[1].GetProperty("insertedValues").GetBoolean().ShouldBeTrue();
        ShouldBeLeftOut(messages[1], "text");
        ShouldBeLeftOut(messages[1], "attachmentNames");
        read.GetProperty("draft").GetProperty("insertedValues").GetBoolean().ShouldBeTrue();
        read.GetRawText().ShouldNotContain("Einsetzwert");
    }

    [Test]
    public async Task A_fill_while_a_tool_round_writes_wins_and_the_round_ends_in_roundConflict()
    {
        var provider = new GatedLlmProvider(LetterWithPlaceholder, honourCancellation: true);
        var owner = await StartAsync(provider);
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);
        var orderId = await CreateModelOrderAsync(client);
        provider.Hold();

        var (_, working) = await McpApi.CallAsync(client, McpToolNames.ReviseDraft, Args(("orderId", orderId), ("instruction", ReviseText)));
        await provider.Started.WaitAsync(TimeSpan.FromSeconds(30));
        var filled = await FillAsync(owner, orderId);
        var filesAfterFill = Directory.GetFiles(_factory!.FilesRoot, "*", SearchOption.AllDirectories).Length;
        provider.Release();
        var (isError, refusal) = await UntilDoneAsync(client, false, working);

        working.GetProperty("status").GetString().ShouldBe(McpViews.StatusWorking);
        isError.ShouldBeTrue(refusal.ToString());
        refusal.GetProperty("code").GetString().ShouldBe(ErrorCodes.RoundConflict);
        var detail = await OrderApi.GetJsonAsync(owner, $"{OrderApi.OrdersPath}/{orderId}");
        detail.GetProperty("currentRound").GetInt32().ShouldBe(1);
        detail.GetProperty("drafts").GetArrayLength().ShouldBe(1);
        var kept = await OrderApi.GetJsonAsync(owner, OrderApi.DraftsPath + filled.Id());
        kept.GetProperty("state").GetString().ShouldBe("AwaitingRelease");
        kept.GetProperty("insertedValues").GetBoolean().ShouldBeTrue();
        kept.GetProperty("body").GetString()!.ShouldContain(RealName);
        kept.Text("sha256").ShouldBe(filled.Text("sha256"));
        Directory.GetFiles(_factory.FilesRoot, "*", SearchOption.AllDirectories).Length.ShouldBe(filesAfterFill);
    }

    [Test]
    public async Task A_token_may_start_ten_writing_jobs_per_hour()
    {
        await StartAsync(null);

        _factory!.Services.GetRequiredService<IOptions<KlacksCommonOptions>>().Value.Mcp.Limits.JobStartsPerTokenPerHour
            .ShouldBe(McpDefaults.JobStartsPerTokenPerHour);
        McpDefaults.JobStartsPerTokenPerHour.ShouldBe(10);
    }

    [Test]
    public async Task Revise_draft_on_a_filled_order_is_refused_before_the_model_is_called()
    {
        var provider = new ScriptedLlmProvider(LetterWithPlaceholder);
        var owner = await StartAsync(provider);
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);
        var orderId = await CreateModelOrderAsync(client);
        await FillAsync(owner, orderId);
        var callsBefore = provider.Requests.Count;

        var (isError, refusal) = await ReviseOverMcpAsync(client, orderId);

        isError.ShouldBeTrue();
        refusal.GetProperty("code").GetString().ShouldBe(ErrorCodes.InsertedValues);
        refusal.GetProperty("reason").GetString().ShouldBe(ErrorReasons.InsertedValues);
        provider.Requests.Count.ShouldBe(callsBefore);
        var detail = await OrderApi.GetJsonAsync(owner, $"{OrderApi.OrdersPath}/{orderId}");
        detail.GetProperty("currentRound").GetInt32().ShouldBe(1);
    }

    [Test]
    public async Task A_discarded_filled_draft_still_blocks_revise_draft()
    {
        var provider = new ScriptedLlmProvider(LetterWithPlaceholder);
        var owner = await StartAsync(provider);
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);
        var orderId = await CreateModelOrderAsync(client);
        var filled = await FillAsync(owner, orderId);
        (await owner.PostAsync(OrderApi.DraftsPath + filled.Id() + "/discard", null)).IsSuccessStatusCode.ShouldBeTrue();
        var callsBefore = provider.Requests.Count;

        var (isError, refusal) = await ReviseOverMcpAsync(client, orderId);

        isError.ShouldBeTrue();
        refusal.GetProperty("code").GetString().ShouldBe(ErrorCodes.InsertedValues);
        provider.Requests.Count.ShouldBe(callsBefore);
    }

    [Test]
    public async Task The_owner_revision_of_a_model_order_needs_the_consent_and_the_new_draft_keeps_the_mark()
    {
        var provider = new ScriptedLlmProvider(LetterWithPlaceholder, PlanAnswers.Letter);
        var owner = await StartAsync(provider);
        var created = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(owner, "Brief zum Termin.", verbatim: false, templateKey: null));
        var orderId = created.GetProperty("orderId").GetString()!;
        await FillAsync(owner, orderId);
        var callsBefore = provider.Requests.Count;

        var refused = await OrderApi.PostMessageAsync(owner, orderId, ReviseText);
        var refusedForm = await PostFormAsync(owner, orderId, confirm: false);

        refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(refused)).ShouldBe(ErrorCodes.InsertedValuesConfirm);
        (await OrderApi.CodeOf(refusedForm)).ShouldBe(ErrorCodes.InsertedValuesConfirm);
        provider.Requests.Count.ShouldBe(callsBefore);

        var confirmed = await OrderApi.TurnAsync(
            await owner.PostAsJsonAsync($"{OrderApi.OrdersPath}/{orderId}/messages", new { text = ReviseText, confirmInsertedValues = true }));

        provider.Requests.Count.ShouldBe(callsBefore + 1);
        JsonSerializer.Serialize(provider.Requests[^1]).ShouldContain(RealName);
        confirmed.GetProperty("round").GetInt32().ShouldBe(2);
        confirmed.GetProperty("draft").GetProperty("insertedValues").GetBoolean().ShouldBeTrue();
        var again = await OrderApi.PostMessageAsync(owner, orderId, ReviseText);
        (await OrderApi.CodeOf(again)).ShouldBe(ErrorCodes.InsertedValuesConfirm);
        var viaForm = await OrderApi.TurnAsync(await PostFormAsync(owner, orderId, confirm: true));
        viaForm.GetProperty("round").GetInt32().ShouldBe(3);
    }

    [Test]
    public async Task A_verbatim_order_needs_no_consent_and_keeps_the_mark()
    {
        var owner = await StartAsync(null);
        var draft = await OrderApi.CreateDraftAsync(owner, "Notiz für NAME-0001", "note");
        await FillAsync(owner, draft.GetProperty("orderId").GetString()!);

        var revised = await OrderApi.TurnAsync(await OrderApi.PostMessageAsync(owner, draft.GetProperty("orderId").GetString()!, $"Notiz für {RealName}, neu"));

        revised.GetProperty("draft").GetProperty("insertedValues").GetBoolean().ShouldBeTrue();
    }

    [Test]
    public async Task The_database_model_has_no_change_without_a_migration()
    {
        await StartAsync(null);
        using var scope = _factory!.Services.CreateScope();

        scope.ServiceProvider.GetRequiredService<PenninoDbContext>().Database.HasPendingModelChanges().ShouldBeFalse();
    }

    private static void ShouldBeLeftOut(JsonElement node, string name)
    {
        if (node.TryGetProperty(name, out var value))
        {
            value.ValueKind.ShouldBe(JsonValueKind.Null, name);
        }
    }

    private static async Task<string> CreateModelOrderAsync(McpClient client)
    {
        var (isError, created) = await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(("instruction", "Brief zum Termin.")));
        (isError, created) = await UntilDoneAsync(client, isError, created);
        isError.ShouldBeFalse(created.ToString());
        return created.GetProperty("turn").GetProperty("orderId").GetString()!;
    }

    private static async Task<(bool IsError, JsonElement Json)> ReviseOverMcpAsync(McpClient client, string orderId)
    {
        var (isError, answer) = await McpApi.CallAsync(client, McpToolNames.ReviseDraft, Args(("orderId", orderId), ("instruction", ReviseText)));
        return await UntilDoneAsync(client, isError, answer);
    }

    private static async Task<(bool IsError, JsonElement Json)> UntilDoneAsync(McpClient client, bool isError, JsonElement answer)
    {
        for (var attempt = 0; attempt < PollAttempts && !isError && answer.GetProperty("status").GetString() == McpViews.StatusWorking; attempt++)
        {
            (isError, answer) = await McpApi.CallAsync(
                client, McpToolNames.GetWritingResult, Args(("jobId", answer.GetProperty("jobId").GetString()!)));
        }

        return (isError, answer);
    }

    private static async Task<JsonElement> FillAsync(HttpClient owner, string orderId)
    {
        var detail = await OrderApi.GetJsonAsync(owner, $"{OrderApi.OrdersPath}/{orderId}");
        var draftId = detail.GetProperty("drafts").EnumerateArray().Last().Id();
        var draft = await OrderApi.GetJsonAsync(owner, OrderApi.DraftsPath + draftId);
        var response = await owner.PostAsJsonAsync(
            OrderApi.DraftsPath + draftId + "/placeholders",
            new { sha256 = draft.Text("sha256"), values = new Dictionary<string, string> { ["NAME-0001"] = RealName } });
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static Task<HttpResponseMessage> PostFormAsync(HttpClient owner, string orderId, bool confirm)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(ReviseText), "text" },
            { new StringContent(confirm ? "true" : "false"), "confirmInsertedValues" },
        };
        return owner.PostAsync($"{OrderApi.OrdersPath}/{orderId}/messages", form);
    }

    private static Dictionary<string, object?> Args(params (string Name, object? Value)[] values) =>
        values.ToDictionary(value => value.Name, value => value.Value);

    private async Task<HttpClient> StartAsync(ILLMProvider? provider)
    {
        _factory = new PenninoApiFactory(services: services =>
        {
            OrderApi.Preview(new StubPreviewConverter())(services);
            services.Configure<KlacksCommonOptions>(options => options.Mcp.Limits.JobWaitMilliseconds = ShortWaitMilliseconds);
            if (provider is not null)
            {
                services.RemoveAll<ILlmProviderFactory>();
                services.AddSingleton<ILlmProviderFactory>(new FakeLlmProviderFactory(provider));
            }
        });
        return await _factory.CreateSignedInClientAsync();
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using CogiArt.Common.Api.Core;
using CogiArt.Common.Api.Mcp;
using CogiArt.Common.Api.Mcp.Tools;
using CogiArt.Dictor.Api.Application.Commands;
using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Application.Mcp;
using CogiArt.Dictor.Api.Infrastructure.Mediator;
using CogiArt.Common.Api.Llm.Providers;
using CogiArt.Dictor.Tests.Integration;
using CogiArt.Dictor.Tests.Llm;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ModelContextProtocol;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// The five MCP tools against the test database through the SDK client, with a fake model: both protocol eras list exactly the five
/// tools; a verbatim and a model draft; a question answered by revise_draft; a slow round answers working and then done through
/// get_writing_result; reading a draft gives text and fields but never its hash, size, filing or preview; the visibility of a token;
/// the origin marker in the owner's API; reading follows the scope but revising only the token's own orders (foreignOrder, checked in the
/// tool and again in the order handler); the refusals busy, writeLimit, unknownJob, notFound, orderReleased and invalidInput; an
/// unknown tool name (release_draft, discard_draft, download) is a protocol error; each tool carries its read-only, destructive,
/// idempotent and open-world hints; the list filters by token and state before its limit; and blank instructions cost no writing budget.
/// </summary>
[TestFixture]
public class McpToolsApiTests
{
    private const int ShortWaitMilliseconds = 1000;

    private DictorApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [TestCase(McpApi.ModernProtocolVersion)]
    [TestCase(McpApi.LegacyProtocolVersion)]
    [TestCase(null)]
    public async Task Each_protocol_era_lists_exactly_the_five_tools_and_the_instructions(string? version)
    {
        var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key, version);

        var tools = await client.ListToolsAsync();

        tools.Select(tool => tool.Name).ShouldBe(McpToolNames.All, ignoreOrder: true);
        client.ServerInstructions.ShouldBe(McpServerTexts.Instructions);
        client.ServerInfo.Name.ShouldBe("cogiart-dictor");
        client.ServerCapabilities.Tools.ShouldNotBeNull();
        client.ServerCapabilities.Resources.ShouldBeNull();
        client.ServerCapabilities.Prompts.ShouldBeNull();
    }

    [TestCase("create_draft", false, false, false, true)]
    [TestCase("revise_draft", false, true, false, true)]
    [TestCase("get_writing_result", true, false, true, false)]
    [TestCase("list_drafts", true, false, true, false)]
    [TestCase("get_draft", true, false, true, false)]
    public async Task Each_tool_carries_its_annotations(string name, bool readOnly, bool destructive, bool idempotent, bool openWorld)
    {
        var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);

        var annotations = (await client.ListToolsAsync()).Single(tool => tool.Name == name).ProtocolTool.Annotations!;

        annotations.ReadOnlyHint.ShouldBe(readOnly);
        annotations.DestructiveHint.ShouldBe(destructive);
        annotations.IdempotentHint.ShouldBe(idempotent);
        annotations.OpenWorldHint.ShouldBe(openWorld);
    }

    [Test]
    public async Task The_list_filters_by_token_and_state_before_the_limit()
    {
        var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);
        var older = await CreateVerbatimAsync(client, "Älter.");
        var released = await CreateVerbatimAsync(client, "Freigegeben.");
        var draft = await OrderApi.GetJsonAsync(owner, OrderApi.DraftsPath + released.GetProperty("draft").GetProperty("draftId").GetString());
        (await OrderApi.ReleaseAsync(owner, draft.Id(), draft.Text("sha256"))).IsSuccessStatusCode.ShouldBeTrue();
        await OrderApi.PostOrderAsync(owner, "Aus der Oberfläche, am neusten.");

        var (_, open) = await McpApi.CallAsync(client, McpToolNames.ListDrafts, Args(("limit", 1)));
        var (_, all) = await McpApi.CallAsync(client, McpToolNames.ListDrafts, Args(("state", "all"), ("limit", 1)));

        open.GetArrayLength().ShouldBe(1);
        open[0].GetProperty("orderId").GetString().ShouldBe(older.GetProperty("orderId").GetString());
        all.GetArrayLength().ShouldBe(1);
        all[0].GetProperty("orderId").GetString().ShouldBe(released.GetProperty("orderId").GetString());
    }

    [Test]
    public async Task Empty_instructions_cost_no_writing_budget()
    {
        var owner = await StartAsync(startsPerHour: 1);
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);

        for (var call = 0; call < 3; call++)
        {
            (await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(("instruction", "  "), ("template", "note"), ("verbatim", true))))
                .Json.GetProperty("code").GetString().ShouldBe("emptyText");
            (await McpApi.CallAsync(client, McpToolNames.ReviseDraft, Args(("orderId", Guid.NewGuid().ToString()), ("instruction", " "))))
                .Json.GetProperty("code").GetString().ShouldBe("emptyText");
        }

        (await CreateVerbatimAsync(client, "Jetzt mit Text.")).GetProperty("orderId").GetString().ShouldNotBeNull();
    }

    private static async Task<JsonElement> CreateVerbatimAsync(ModelContextProtocol.Client.McpClient client, string text)
    {
        var (isError, created) = await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(
            ("instruction", text), ("template", "note"), ("verbatim", true)));
        isError.ShouldBeFalse(created.ToString());
        return created.GetProperty("turn");
    }

    [TestCase("release_draft")]
    [TestCase("discard_draft")]
    [TestCase("download")]
    [TestCase("save_llm_settings")]
    public async Task A_tool_that_does_not_exist_is_a_protocol_error(string name)
    {
        var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);

        var error = await Should.ThrowAsync<McpProtocolException>(() => client.CallToolAsync(name).AsTask());

        error.Message.ShouldContain(McpToolTexts.UnknownTool);
    }

    [Test]
    public async Task A_verbatim_draft_is_done_at_once_and_reading_it_gives_text_without_hash_or_file()
    {
        var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);

        var (isError, created) = await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(
            ("instruction", "Liebe Anna, danke für alles."), ("template", "note"), ("verbatim", true)));
        isError.ShouldBeFalse(created.ToString());
        created.GetProperty("status").GetString().ShouldBe("done");
        var turn = created.GetProperty("turn");
        var orderId = turn.GetProperty("orderId").GetString()!;
        var draft = turn.GetProperty("draft");
        draft.GetProperty("body").GetString()!.ShouldContain("Liebe Anna");
        ShouldHaveNoReleaseData(draft);

        var (_, read) = await McpApi.CallAsync(client, McpToolNames.GetDraft, Args(("orderId", orderId)));
        read.GetProperty("messages")[0].GetProperty("viaTool").GetString().ShouldBe("Claude Code");
        read.GetProperty("messages")[0].GetProperty("attachmentNames").GetArrayLength().ShouldBe(0);
        ShouldHaveNoReleaseData(read.GetProperty("draft"));
        read.GetProperty("draft").GetProperty("draftId").GetString().ShouldBe(draft.GetProperty("draftId").GetString());
    }

    [Test]
    public async Task A_verbatim_draft_over_the_tool_holds_pasted_text_without_its_envelope_and_the_order_keeps_it()
    {
        const string code = "0123456789abcdef";
        var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);
        string Wrapped(string text) => $"<<pasted-text {code}>>\n{PastedTextMarks.Notice}\n{text}\n<</pasted-text {code}>>";

        var created = await CreateVerbatimAsync(client, Wrapped("Liebe Anna\n\nDanke."));
        var orderId = created.GetProperty("orderId").GetString()!;
        var (_, revised) = await McpApi.CallAsync(client, McpToolNames.ReviseDraft, Args(("orderId", orderId), ("instruction", Wrapped("Liebe Berta"))));
        var (_, read) = await McpApi.CallAsync(client, McpToolNames.GetDraft, Args(("orderId", orderId)));

        created.GetProperty("draft").GetProperty("body").GetString()!.Trim().ShouldBe("Liebe Anna\n\nDanke.");
        created.GetProperty("draft").GetProperty("subject").GetString().ShouldBe("Liebe Anna");
        revised.GetProperty("turn").GetProperty("draft").GetProperty("body").GetString()!.Trim().ShouldBe("Liebe Berta");
        read.GetProperty("messages")[0].GetProperty("text").GetString().ShouldBe(Wrapped("Liebe Anna\n\nDanke."));
    }

    [Test]
    public async Task Create_revise_and_read_report_the_open_placeholders_count()
    {
        var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);

        var (_, created) = await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(
            ("instruction", "Liebe NAME-0001-1, NAME-0001 und MAIL-0001 und NAME-0001 wieder."), ("template", "note"), ("verbatim", true)));
        var orderId = created.GetProperty("turn").GetProperty("orderId").GetString()!;
        var (_, revised) = await McpApi.CallAsync(client, McpToolNames.ReviseDraft, Args(
            ("orderId", orderId), ("instruction", "Danke NAME-0002. EMAIL-0001 ist keiner.")));
        var (_, read) = await McpApi.CallAsync(client, McpToolNames.GetDraft, Args(("orderId", orderId)));

        created.GetProperty("turn").GetProperty("draft").GetProperty("openPlaceholders").GetInt32().ShouldBe(3);
        revised.GetProperty("turn").GetProperty("draft").GetProperty("openPlaceholders").GetInt32().ShouldBe(1);
        read.GetProperty("draft").GetProperty("openPlaceholders").GetInt32().ShouldBe(1);
    }

    [Test]
    public async Task A_deck_is_read_as_a_text_outline_without_slides_in_the_fields_and_cannot_be_verbatim()
    {
        var owner = await StartAsync(new ScriptedLlmProvider(PlanAnswers.Slides));
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);

        var (isError, created) = await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(
            ("instruction", "Präsentation Ergebnisse Q4"), ("template", "slides")));
        if (!isError && created.GetProperty("status").GetString() == "working")
        {
            (isError, created) = await PollAsync(client, created.GetProperty("jobId").GetString()!);
        }

        isError.ShouldBeFalse(created.ToString());
        created.GetProperty("turn").GetProperty("draft").GetProperty("fields").TryGetProperty("slides", out _).ShouldBeFalse();
        created.GetProperty("turn").GetProperty("draft").GetProperty("body").GetString()!.ShouldStartWith("1. Ergebnisse Q4 2026");
        var orderId = created.GetProperty("turn").GetProperty("orderId").GetString()!;
        var (_, read) = await McpApi.CallAsync(client, McpToolNames.GetDraft, Args(("orderId", orderId)));
        var draft = read.GetProperty("draft");
        var verbatim = await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(("instruction", "x"), ("template", "slides"), ("verbatim", true)));

        draft.GetProperty("format").GetString().ShouldBe("Pptx");
        var body = draft.GetProperty("body").GetString()!;
        body.ShouldStartWith("1. Ergebnisse Q4 2026\n   Team-Meeting");
        body.ShouldContain("\n\n3. Was gut lief\n   - Umsatz über Plan\n     - +8 % gegenüber Q3\n   - Zwei neue Kunden\n   Notes: Zahlen aus dem Monatsbericht nennen.");
        body.ShouldContain("   Vorher:\n   - Manuelle Planung\n   Nachher:\n   - Automatische Vorschläge");
        body.ShouldContain("   Monat | Umsatz | Kunden\n   Oktober | CHF 120'000 | 41\n   November | CHF 131'500 | ");
        body.ShouldEndWith("6. Danke\n   Fragen?");
        draft.GetProperty("truncated").GetBoolean().ShouldBeFalse();
        var fields = draft.GetProperty("fields");
        fields.TryGetProperty("slides", out _).ShouldBeFalse();
        fields.GetProperty("title").GetString().ShouldBe("Ergebnisse Q4 2026");
        fields.GetProperty("subtitle").GetString().ShouldBe("Team-Meeting, 12. Januar 2027");
        ShouldHaveNoReleaseData(draft);
        verbatim.IsError.ShouldBeTrue();
        verbatim.Json.GetProperty("code").GetString().ShouldBe("unknownTemplate");
        var owners = await OrderApi.GetJsonAsync(owner, $"{OrderApi.DraftsPath}{draft.GetProperty("draftId").GetString()}");
        owners.GetProperty("fields").GetProperty("slides").GetArrayLength().ShouldBe(6);
        owners.GetProperty("body").GetString().ShouldBeEmpty();
    }

    [Test]
    public async Task The_owner_sees_the_origin_marker_on_the_message_and_in_the_list()
    {
        var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner, "Claude Desktop");
        await using var client = await McpApi.ConnectAsync(_factory!, key);

        var (_, created) = await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(
            ("instruction", "Kurze Notiz."), ("template", "note"), ("verbatim", true)));
        var orderId = created.GetProperty("turn").GetProperty("orderId").GetString()!;

        var detail = await OrderApi.GetJsonAsync(owner, $"{OrderApi.OrdersPath}/{orderId}");
        var via = detail.GetProperty("messages")[0].GetProperty("viaTool");
        via.GetProperty("label").GetString().ShouldBe("Claude Desktop");
        via.GetProperty("displaySuffix").GetString().ShouldBe(key[^4..]);
        var list = await OrderApi.GetJsonAsync(owner, OrderApi.OrdersPath);
        list[0].GetProperty("viaTool").GetProperty("label").GetString().ShouldBe("Claude Desktop");
        list[0].GetProperty("pendingQuestion").ValueKind.ShouldBe(JsonValueKind.Null);
        detail.GetRawText().ShouldNotContain(key);
    }

    [Test]
    public async Task A_question_is_answered_with_revise_draft_and_the_model_writes_the_draft()
    {
        var owner = await StartAsync(new ScriptedLlmProvider(PlanAnswers.Question, PlanAnswers.Letter));
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);

        var (_, asked) = await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(("instruction", "Schreib einen Brief.")));
        var turn = asked.GetProperty("turn");
        turn.GetProperty("state").GetString().ShouldBe("AwaitingAnswer");
        turn.GetProperty("question").GetString().ShouldBe("An wen geht der Brief?");
        var orderId = turn.GetProperty("orderId").GetString()!;
        var (_, listed) = await McpApi.CallAsync(client, McpToolNames.ListDrafts);
        listed[0].GetProperty("pendingQuestion").GetString().ShouldBe("An wen geht der Brief?");

        var (isError, answered) = await McpApi.CallAsync(client, McpToolNames.ReviseDraft, Args(
            ("orderId", orderId), ("instruction", "An die Vermietung AG.")));

        isError.ShouldBeFalse(answered.ToString());
        answered.GetProperty("turn").GetProperty("draft").GetProperty("templateKey").GetString().ShouldBe("letter");
        answered.GetProperty("turn").GetProperty("round").GetInt32().ShouldBe(2);
    }

    [Test]
    public async Task A_slow_round_answers_working_and_get_writing_result_answers_done_later()
    {
        var provider = new BlockingLlmProvider(PlanAnswers.Letter);
        var owner = await StartAsync(provider);
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);

        var (_, working) = await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(("instruction", "Kündige meine Wohnung.")));
        working.GetProperty("status").GetString().ShouldBe("working");
        var jobId = working.GetProperty("jobId").GetString()!;
        var (busy, refusal) = await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(("instruction", "Noch einer.")));
        busy.ShouldBeTrue();
        refusal.GetProperty("code").GetString().ShouldBe("busy");
        refusal.GetProperty("jobId").GetString().ShouldBe(jobId);

        provider.Release();
        var (_, done) = await PollAsync(client, jobId);

        done.GetProperty("status").GetString().ShouldBe("done");
        done.GetProperty("turn").GetProperty("draft").GetProperty("templateKey").GetString().ShouldBe("letter");
        provider.Calls.ShouldBe(1);
    }

    [Test]
    public async Task Another_tokens_job_id_is_unknown()
    {
        var provider = new BlockingLlmProvider(PlanAnswers.Letter);
        var owner = await StartAsync(provider);
        var (_, first) = await McpApi.CreateTokenAsync(owner);
        var (_, second) = await McpApi.CreateTokenAsync(owner, "Other");
        await using var firstClient = await McpApi.ConnectAsync(_factory!, first);
        await using var secondClient = await McpApi.ConnectAsync(_factory!, second);

        var (_, working) = await McpApi.CallAsync(firstClient, McpToolNames.CreateDraft, Args(("instruction", "Brief.")));
        var (isError, refusal) = await McpApi.CallAsync(secondClient, McpToolNames.GetWritingResult, Args(
            ("jobId", working.GetProperty("jobId").GetString())));
        provider.Release();

        isError.ShouldBeTrue();
        refusal.GetProperty("code").GetString().ShouldBe("unknownJob");
    }

    [Test]
    public async Task A_token_with_own_orders_sees_neither_ui_orders_nor_those_of_another_token()
    {
        var owner = await StartAsync();
        var uiOrder = (await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(owner, "Aus der Oberfläche."))).GetProperty("orderId").GetString()!;
        var (_, own) = await McpApi.CreateTokenAsync(owner);
        var (_, other) = await McpApi.CreateTokenAsync(owner, "Other");
        var (_, all) = await McpApi.CreateTokenAsync(owner, "All", McpScopes.AllOrders);
        await using var ownClient = await McpApi.ConnectAsync(_factory!, own);
        await using var otherClient = await McpApi.ConnectAsync(_factory!, other);
        await using var allClient = await McpApi.ConnectAsync(_factory!, all);
        var (_, created) = await McpApi.CallAsync(otherClient, McpToolNames.CreateDraft, Args(
            ("instruction", "Vom anderen."), ("template", "note"), ("verbatim", true)));
        var otherOrder = created.GetProperty("turn").GetProperty("orderId").GetString()!;

        var (_, ownList) = await McpApi.CallAsync(ownClient, McpToolNames.ListDrafts, Args(("state", "all")));
        var (_, allList) = await McpApi.CallAsync(allClient, McpToolNames.ListDrafts, Args(("state", "all")));

        ownList.GetArrayLength().ShouldBe(0);
        allList.GetArrayLength().ShouldBe(2);
        foreach (var orderId in new[] { uiOrder, otherOrder })
        {
            (await McpApi.CallAsync(ownClient, McpToolNames.GetDraft, Args(("orderId", orderId)))).Json.GetProperty("code").GetString().ShouldBe("notFound");
            (await McpApi.CallAsync(ownClient, McpToolNames.ReviseDraft, Args(("orderId", orderId), ("instruction", "Neu."))))
                .Json.GetProperty("code").GetString().ShouldBe("notFound");
        }

        (await McpApi.CallAsync(allClient, McpToolNames.GetDraft, Args(("orderId", uiOrder)))).IsError.ShouldBeFalse();
    }

    [Test]
    public async Task An_all_orders_token_reads_every_order_but_revises_only_its_own()
    {
        var owner = await StartAsync();
        var uiOrder = (await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(owner, "Aus der Oberfläche."))).GetProperty("orderId").GetString()!;
        var (_, other) = await McpApi.CreateTokenAsync(owner, "Other", McpScopes.AllOrders);
        var (_, all) = await McpApi.CreateTokenAsync(owner, "All", McpScopes.AllOrders);
        await using var otherClient = await McpApi.ConnectAsync(_factory!, other);
        await using var allClient = await McpApi.ConnectAsync(_factory!, all);
        var otherOrder = (await CreateVerbatimAsync(otherClient, "Vom anderen.")).GetProperty("orderId").GetString()!;
        var ownOrder = (await CreateVerbatimAsync(allClient, "Vom eigenen.")).GetProperty("orderId").GetString()!;

        foreach (var orderId in new[] { uiOrder, otherOrder })
        {
            (await McpApi.CallAsync(allClient, McpToolNames.GetDraft, Args(("orderId", orderId)))).IsError.ShouldBeFalse();
            var (isError, refusal) = await McpApi.CallAsync(allClient, McpToolNames.ReviseDraft, Args(("orderId", orderId), ("instruction", "Neu.")));
            isError.ShouldBeTrue();
            refusal.GetProperty("code").GetString().ShouldBe(ErrorCodes.ForeignOrder);
            refusal.GetProperty("reason").GetString().ShouldBe(ErrorReasons.ForeignOrder);
            (await OrderApi.GetJsonAsync(owner, $"{OrderApi.OrdersPath}/{orderId}")).GetProperty("currentRound").GetInt32().ShouldBe(1);
        }

        var (ownError, revised) = await McpApi.CallAsync(allClient, McpToolNames.ReviseDraft, Args(("orderId", ownOrder), ("instruction", "Neu.")));
        ownError.ShouldBeFalse(revised.ToString());
        revised.GetProperty("turn").GetProperty("round").GetInt32().ShouldBe(2);
    }

    [Test]
    public async Task The_order_handler_refuses_a_tool_round_on_an_order_another_token_created()
    {
        var owner = await StartAsync();
        var (otherId, other) = await McpApi.CreateTokenAsync(owner, "Other");
        var (allId, _) = await McpApi.CreateTokenAsync(owner, "All", McpScopes.AllOrders);
        await using var otherClient = await McpApi.ConnectAsync(_factory!, other);
        var orderId = (await CreateVerbatimAsync(otherClient, "Vom anderen.")).GetProperty("orderId").GetString()!;
        using var scope = _factory!.Services.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var refused = await mediator.Send(new ReviseOrderCommand(
            Guid.Parse(orderId), "Neu.", [], new ToolOrigin(Guid.Parse(allId), "All", "abcd")));
        var allowed = await mediator.Send(new ReviseOrderCommand(
            Guid.Parse(orderId), "Neu.", [], new ToolOrigin(Guid.Parse(otherId), "Other", "abcd")));

        refused.Succeeded.ShouldBeFalse();
        refused.ErrorCode.ShouldBe(ErrorCodes.ForeignOrder);
        allowed.Succeeded.ShouldBeTrue(allowed.ErrorCode);
    }

    [Test]
    public async Task A_draft_of_another_order_is_not_found()
    {
        var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner, scope: McpScopes.AllOrders);
        await using var client = await McpApi.ConnectAsync(_factory!, key);
        var first = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(owner, "Erster."));
        var second = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(owner, "Zweiter."));

        var (isError, refusal) = await McpApi.CallAsync(client, McpToolNames.GetDraft, Args(
            ("orderId", first.GetProperty("orderId").GetString()), ("draftId", second.GetProperty("draft").GetProperty("id").GetString())));

        isError.ShouldBeTrue();
        refusal.GetProperty("code").GetString().ShouldBe("notFound");
    }

    [Test]
    public async Task A_released_order_cannot_be_revised_and_drops_out_of_the_open_list()
    {
        var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);
        var (_, created) = await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(
            ("instruction", "Freizugeben."), ("template", "note"), ("verbatim", true)));
        var orderId = created.GetProperty("turn").GetProperty("orderId").GetString()!;
        var draft = await OrderApi.GetJsonAsync(owner, OrderApi.DraftsPath + created.GetProperty("turn").GetProperty("draft").GetProperty("draftId").GetString());
        (await OrderApi.ReleaseAsync(owner, draft.Id(), draft.Text("sha256"))).IsSuccessStatusCode.ShouldBeTrue();

        var (_, open) = await McpApi.CallAsync(client, McpToolNames.ListDrafts);
        var (_, all) = await McpApi.CallAsync(client, McpToolNames.ListDrafts, Args(("state", "all"), ("limit", 1)));
        var (isError, refusal) = await McpApi.CallAsync(client, McpToolNames.ReviseDraft, Args(("orderId", orderId), ("instruction", "Neu.")));

        open.GetArrayLength().ShouldBe(0);
        all.GetArrayLength().ShouldBe(1);
        isError.ShouldBeTrue();
        refusal.GetProperty("code").GetString().ShouldBe("orderReleased");
    }

    [Test]
    public async Task The_writing_budget_of_a_token_ends_in_writeLimit()
    {
        var owner = await StartAsync(startsPerHour: 2);
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);
        var arguments = Args(("instruction", "Notiz."), ("template", "note"), ("verbatim", true));

        (await McpApi.CallAsync(client, McpToolNames.CreateDraft, arguments)).IsError.ShouldBeFalse();
        (await McpApi.CallAsync(client, McpToolNames.CreateDraft, arguments)).IsError.ShouldBeFalse();
        var (isError, refusal) = await McpApi.CallAsync(client, McpToolNames.CreateDraft, arguments);

        isError.ShouldBeTrue();
        refusal.GetProperty("code").GetString().ShouldBe("writeLimit");
    }

    [Test]
    public async Task Refusals_carry_dictor_codes_and_wrong_arguments_are_invalidInput()
    {
        var owner = await StartAsync();
        var (_, key) = await McpApi.CreateTokenAsync(owner);
        await using var client = await McpApi.ConnectAsync(_factory!, key);

        (await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(("instruction", "x"), ("template", "nope"), ("verbatim", true))))
            .Json.GetProperty("code").GetString().ShouldBe("unknownTemplate");
        (await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(("instruction", "x"))))
            .Json.GetProperty("code").GetString().ShouldBe("noModel");
        (await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(("instruction", "   "), ("template", "note"), ("verbatim", true))))
            .Json.GetProperty("code").GetString().ShouldBe("emptyText");
        (await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(("instruction", "x"), ("sha256", "abc"))))
            .Json.GetProperty("code").GetString().ShouldBe("invalidInput");
        (await McpApi.CallAsync(client, McpToolNames.CreateDraft, Args(("instruction", new string('a', 20001)))))
            .Json.GetProperty("code").GetString().ShouldBe("invalidInput");
        (await McpApi.CallAsync(client, McpToolNames.ListDrafts, Args(("limit", 51))))
            .Json.GetProperty("code").GetString().ShouldBe("invalidInput");
        (await McpApi.CallAsync(client, McpToolNames.GetDraft, Args(("orderId", "no-guid"))))
            .Json.GetProperty("code").GetString().ShouldBe("invalidInput");
        (await McpApi.CallAsync(client, McpToolNames.GetDraft, Args(("orderId", Guid.NewGuid().ToString()))))
            .Json.GetProperty("code").GetString().ShouldBe("notFound");
        (await McpApi.CallAsync(client, McpToolNames.GetWritingResult, Args(("jobId", Guid.NewGuid().ToString()))))
            .Json.GetProperty("code").GetString().ShouldBe("unknownJob");
        (await OrderApi.GetJsonAsync(owner, OrderApi.OrdersPath)).GetArrayLength().ShouldBe(0);
    }

    private static void ShouldHaveNoReleaseData(JsonElement draft)
    {
        foreach (var name in new[] { "sha256", "sizeBytes", "filingId", "previewAvailable" })
        {
            draft.TryGetProperty(name, out _).ShouldBeFalse(name);
        }
    }

    private static async Task<(bool IsError, JsonElement Json)> PollAsync(ModelContextProtocol.Client.McpClient client, string jobId)
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var result = await McpApi.CallAsync(client, McpToolNames.GetWritingResult, Args(("jobId", jobId)));
            if (result.IsError || result.Json.GetProperty("status").GetString() == "done")
            {
                return result;
            }
        }

        throw new InvalidOperationException("The job did not end.");
    }

    private static Dictionary<string, object?> Args(params (string Name, object? Value)[] values) =>
        values.ToDictionary(value => value.Name, value => value.Value);

    private async Task<HttpClient> StartAsync(ILLMProvider? provider = null, int startsPerHour = McpDefaults.JobStartsPerTokenPerHour)
    {
        _factory = new DictorApiFactory(services: services =>
        {
            OrderApi.Preview(new StubPreviewConverter())(services);
            services.Configure<CogiArtCommonOptions>(options =>
            {
                options.Mcp.Limits.JobWaitMilliseconds = ShortWaitMilliseconds;
                options.Mcp.Limits.JobStartsPerTokenPerHour = startsPerHour;
            });
            if (provider is not null)
            {
                services.RemoveAll<ILlmProviderFactory>();
                services.AddSingleton<ILlmProviderFactory>(new FakeLlmProviderFactory(provider));
            }
        });
        return await _factory.CreateSignedInClientAsync();
    }
}

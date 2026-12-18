// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Common.Api.Llm.Clients;
using Klacks.Common.Api.Llm.Providers;
using Klacks.Pennino.Tests.Integration;
using Klacks.Pennino.Tests.Llm;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// The free order against the test database with a fake model: model letters and offers, questions and their answers, Markdown
/// drafts and their release, and the refusals of the model path.
/// </summary>
[TestFixture]
public class FreeOrderApiTests
{
    private PenninoApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [Test]
    public async Task A_model_order_gives_a_letter_with_the_owner_details_and_the_model_fields()
    {
        var provider = new ScriptedLlmProvider(PlanAnswers.Letter);
        using var client = await SignedInAsync(provider);
        await client.PutAsJsonAsync(ProfilePath, new { sender = "Hans Muster\nBahnhofstrasse 1", place = "Bern", signature = "Hans Muster", language = "de" });

        var turn = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(client, "Kündige meine Wohnung.", verbatim: false, templateKey: null));
        var draft = turn.GetProperty("draft");

        turn.Text("state").ShouldBe("Open");
        turn.GetProperty("question").ValueKind.ShouldBe(JsonValueKind.Null);
        draft.Text("composedBy").ShouldBe("Model");
        draft.Text("templateKey").ShouldBe("letter");
        draft.Text("format").ShouldBe("Docx");
        draft.Text("subject").ShouldBe("Kündigung des Mietvertrags");
        draft.GetProperty("fields").Text("salutation").ShouldBe("Sehr geehrte Damen und Herren");
        draft.GetProperty("previewAvailable").GetBoolean().ShouldBeTrue();
        provider.Requests.Single().Message.ShouldContain("Kündige meine Wohnung.");
        var orders = await OrderApi.GetJsonAsync(client, OrderApi.OrdersPath);
        orders[0].Text("subject").ShouldBe("Kündigung des Mietvertrags");
    }

    [Test]
    public async Task An_offer_carries_the_totals_computed_by_the_server()
    {
        using var client = await SignedInAsync(new ScriptedLlmProvider(PlanAnswers.Offer));

        var draft = (await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(client, "Offerte drei Beratungstage", verbatim: false, templateKey: null)))
            .GetProperty("draft");

        draft.Text("templateKey").ShouldBe("offer");
        var fields = draft.GetProperty("fields");
        fields.GetProperty("total").GetDecimal().ShouldBe(3650.00m);
        fields.GetProperty("positions")[0].GetProperty("lineTotal").GetDecimal().ShouldBe(3600.00m);
        fields.Text("currency").ShouldBe("CHF");
    }

    [Test]
    public async Task A_question_is_stored_and_the_answer_runs_the_planning_again_with_the_whole_conversation()
    {
        var provider = new ScriptedLlmProvider(PlanAnswers.Question, PlanAnswers.Letter);
        using var client = await SignedInAsync(provider);

        var asked = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(client, "Schreib einen Brief.", verbatim: false, templateKey: null));
        var orderId = asked.Text("orderId");
        var waiting = await OrderApi.GetJsonAsync(client, $"{OrderApi.OrdersPath}/{orderId}");
        var waitingList = await OrderApi.GetJsonAsync(client, OrderApi.OrdersPath);
        var answered = await OrderApi.TurnAsync(await OrderApi.PostMessageAsync(client, orderId, "An die Vermietung AG."));
        var order = await OrderApi.GetJsonAsync(client, $"{OrderApi.OrdersPath}/{orderId}");

        asked.Text("state").ShouldBe("AwaitingAnswer");
        asked.Text("question").ShouldBe("An wen geht der Brief?");
        asked.GetProperty("draft").ValueKind.ShouldBe(JsonValueKind.Null);
        waiting.GetProperty("drafts").GetArrayLength().ShouldBe(0);
        waitingList[0].GetProperty("latestDraft").ValueKind.ShouldBe(JsonValueKind.Null);
        waitingList[0].Text("state").ShouldBe("AwaitingAnswer");
        answered.Text("state").ShouldBe("Open");
        answered.GetProperty("round").GetInt32().ShouldBe(2);
        answered.GetProperty("draft").GetProperty("round").GetInt32().ShouldBe(2);
        order.GetProperty("messages").EnumerateArray().Select(message => message.Text("author")).ShouldBe(["Owner", "Pennino", "Owner"]);
        provider.Requests[1].Message.ShouldContain("<assistant_question>\nAn wen geht der Brief?");
        provider.Requests[1].Message.ShouldContain("An die Vermietung AG.");
    }

    [Test]
    public async Task A_question_during_a_revision_leaves_the_draft_releasable()
    {
        using var client = await SignedInAsync(new ScriptedLlmProvider(PlanAnswers.Letter, PlanAnswers.Question));
        var draft = (await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(client, "Brief", verbatim: false, templateKey: null))).GetProperty("draft");

        var asked = await OrderApi.TurnAsync(await OrderApi.PostMessageAsync(client, draft.Text("orderId"), "Ändere den Empfänger."));
        var release = await OrderApi.ReleaseAsync(client, draft.Id(), draft.Text("sha256"));

        asked.Text("state").ShouldBe("AwaitingAnswer");
        release.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task A_model_ticket_is_a_deterministic_markdown_file_that_releases_and_downloads_as_markdown()
    {
        using var client = await SignedInAsync(new ScriptedLlmProvider(PlanAnswers.Ticket));

        var draft = (await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(client, "Ticket: Login langsam", verbatim: false, templateKey: null)))
            .GetProperty("draft");
        var release = await OrderApi.ReleaseAsync(client, draft.Id(), draft.Text("sha256"));
        var filing = await release.Content.ReadFromJsonAsync<JsonElement>();
        var download = await client.GetAsync($"{OrderApi.FilingsPath}/{filing.Id()}/download");
        var bytes = await download.Content.ReadAsByteArrayAsync();

        const string expected = "# Login-Seite lädt langsam\n\n## Schritte\n\n1. Seite öffnen\n";
        draft.Text("format").ShouldBe("Markdown");
        draft.Text("body").ShouldBe(expected);
        draft.GetProperty("previewAvailable").GetBoolean().ShouldBeFalse();
        draft.Text("sha256").ShouldBe(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(expected))));
        release.StatusCode.ShouldBe(HttpStatusCode.OK);
        filing.Text("fileName").ShouldEndWith(".md");
        filing.Text("fileName").ShouldStartWith("Login-Seite-lädt-langsam_");
        download.Content.Headers.ContentType!.MediaType.ShouldBe("text/markdown");
        download.Content.Headers.ContentType.CharSet.ShouldBe("utf-8");
        bytes.ShouldBe(Encoding.UTF8.GetBytes(expected));
        (await client.GetAsync(OrderApi.DraftsPath + draft.Id() + "/preview.pdf")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task A_model_sheet_is_an_excel_draft_with_preview_that_releases_and_downloads_as_xlsx()
    {
        using var client = await SignedInAsync(new ScriptedLlmProvider(PlanAnswers.Sheet));

        var draft = (await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(client, "Kostenaufstellung Sommerfest", verbatim: false, templateKey: null)))
            .GetProperty("draft");
        var release = await OrderApi.ReleaseAsync(client, draft.Id(), draft.Text("sha256"));
        var filing = await release.Content.ReadFromJsonAsync<JsonElement>();
        var download = await client.GetAsync($"{OrderApi.FilingsPath}/{filing.Id()}/download");
        var bytes = await download.Content.ReadAsByteArrayAsync();

        draft.Text("templateKey").ShouldBe("sheet");
        draft.Text("format").ShouldBe("Xlsx");
        draft.Text("subject").ShouldBe("Kostenaufstellung Sommerfest");
        draft.Text("body").ShouldBeEmpty();
        draft.GetProperty("previewAvailable").GetBoolean().ShouldBeTrue();
        var sheet = draft.GetProperty("fields").GetProperty("sheets")[0];
        sheet.GetProperty("columns")[2].Text("type").ShouldBe("currency");
        sheet.GetProperty("rows").GetArrayLength().ShouldBe(3);
        (await client.GetAsync(OrderApi.DraftsPath + draft.Id() + "/preview.pdf")).StatusCode.ShouldBe(HttpStatusCode.OK);
        release.StatusCode.ShouldBe(HttpStatusCode.OK);
        filing.Text("fileName").ShouldStartWith("Kostenaufstellung-Sommerfest_");
        filing.Text("fileName").ShouldEndWith(".xlsx");
        download.Content.Headers.ContentType!.MediaType.ShouldBe("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        Convert.ToHexStringLower(SHA256.HashData(bytes)).ShouldBe(draft.Text("sha256"));
        using var workbook = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Open(new MemoryStream(bytes), isEditable: false);
        workbook.WorkbookPart!.WorksheetParts.Single().Worksheet.Descendants<DocumentFormat.OpenXml.Spreadsheet.CellFormula>()
            .Single().Text.ShouldBe("SUM(C2:C4)");
    }

    [Test]
    public async Task A_model_deck_is_a_powerpoint_draft_with_preview_that_releases_and_downloads_as_pptx()
    {
        using var client = await SignedInAsync(new ScriptedLlmProvider(PlanAnswers.Slides));

        var draft = (await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(client, "Präsentation Ergebnisse Q4", verbatim: false, templateKey: null)))
            .GetProperty("draft");
        var release = await OrderApi.ReleaseAsync(client, draft.Id(), draft.Text("sha256"));
        var filing = await release.Content.ReadFromJsonAsync<JsonElement>();
        var download = await client.GetAsync($"{OrderApi.FilingsPath}/{filing.Id()}/download");
        var bytes = await download.Content.ReadAsByteArrayAsync();

        draft.Text("templateKey").ShouldBe("slides");
        draft.Text("format").ShouldBe("Pptx");
        draft.Text("subject").ShouldBe("Ergebnisse Q4 2026");
        draft.Text("body").ShouldBeEmpty();
        draft.GetProperty("previewAvailable").GetBoolean().ShouldBeTrue();
        var slides = draft.GetProperty("fields").GetProperty("slides");
        slides.GetArrayLength().ShouldBe(6);
        slides[3].Text("layout").ShouldBe("twoColumn");
        slides[2].GetProperty("bullets")[2].Text("text").ShouldBe("Zwei neue Kunden");
        (await client.GetAsync(OrderApi.DraftsPath + draft.Id() + "/preview.pdf")).StatusCode.ShouldBe(HttpStatusCode.OK);
        release.StatusCode.ShouldBe(HttpStatusCode.OK);
        filing.Text("fileName").ShouldStartWith("Ergebnisse-Q4-2026_");
        filing.Text("fileName").ShouldEndWith(".pptx");
        download.Content.Headers.ContentType!.MediaType.ShouldBe("application/vnd.openxmlformats-officedocument.presentationml.presentation");
        Convert.ToHexStringLower(SHA256.HashData(bytes)).ShouldBe(draft.Text("sha256"));
        using var deck = DocumentFormat.OpenXml.Packaging.PresentationDocument.Open(new MemoryStream(bytes), isEditable: false);
        deck.PresentationPart!.SlideParts.Count().ShouldBe(6);
    }

    [Test]
    public async Task A_revision_of_a_deck_shows_the_model_the_previous_slides_and_a_discard_deletes_the_pptx()
    {
        var provider = new ScriptedLlmProvider(PlanAnswers.Slides, PlanAnswers.Slides);
        using var client = await SignedInAsync(provider);

        var turn = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(client, "Präsentation", verbatim: false, templateKey: null));
        var revised = await OrderApi.TurnAsync(await OrderApi.PostMessageAsync(client, turn.Text("orderId"), "Folie 3 kürzer"));
        var before = Files();
        var discard = await client.PostAsync(OrderApi.DraftsPath + revised.GetProperty("draft").Id() + "/discard", null);
        var verbatim = await OrderApi.PostOrderAsync(client, "Folien", verbatim: true, templateKey: "slides");

        provider.Requests[1].Message.ShouldContain("Template: slides");
        provider.Requests[1].Message.ShouldContain("\"layout\":\"twoColumn\"");
        provider.Requests[1].Message.ShouldContain("Zahlen aus dem Monatsbericht nennen.");
        before.Count(name => name.EndsWith(".pptx", StringComparison.Ordinal)).ShouldBe(1);
        discard.StatusCode.ShouldBe(HttpStatusCode.OK);
        Files().ShouldNotContain(name => name.EndsWith(".pptx", StringComparison.Ordinal));
        verbatim.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await OrderApi.CodeOf(verbatim)).ShouldBe("unknownTemplate");
    }

    [Test]
    public async Task A_revision_of_a_sheet_shows_the_model_the_previous_sheet_and_a_sheet_cannot_be_verbatim()
    {
        var provider = new ScriptedLlmProvider(PlanAnswers.Sheet, PlanAnswers.Sheet);
        using var client = await SignedInAsync(provider);

        var turn = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(client, "Kostenaufstellung", verbatim: false, templateKey: null));
        var revised = await OrderApi.PostMessageAsync(client, turn.Text("orderId"), "Getränke auf 650");
        var verbatim = await OrderApi.PostOrderAsync(client, "Tabelle", verbatim: true, templateKey: "sheet");

        revised.StatusCode.ShouldBe(HttpStatusCode.Created);
        provider.Requests[1].Message.ShouldContain("Template: sheet");
        provider.Requests[1].Message.ShouldContain("[\"Miete\",1,800,\"2027-06-30\",0.3,true]");
        verbatim.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await OrderApi.CodeOf(verbatim)).ShouldBe("unknownTemplate");
    }

    [Test]
    public async Task A_verbatim_markdown_order_needs_no_model_and_takes_the_text_as_it_is()
    {
        using var client = await SignedInAsync();

        var draft = await OrderApi.CreateDraftAsync(client, "# Notiz\r\nZeile", "markdown");
        var note = await OrderApi.CreateDraftAsync(client, "Protokoll Sitzung\n\nText", "note");

        draft.Text("composedBy").ShouldBe("Verbatim");
        draft.Text("body").ShouldBe("# Notiz\nZeile\n");
        draft.Text("subject").ShouldBe("Notiz");
        note.Text("format").ShouldBe("Docx");
        note.GetProperty("fields").Text("title").ShouldBe("Protokoll Sitzung");
    }

    [Test]
    public async Task An_answer_still_invalid_after_the_retry_is_502_invalid_answer_and_stores_nothing()
    {
        var provider = new ScriptedLlmProvider(PlanAnswers.UnknownTemplate);
        using var client = await SignedInAsync(provider);

        var response = await OrderApi.PostOrderAsync(client, "Rechnung bitte", verbatim: false, templateKey: null);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.StatusCode.ShouldBe(HttpStatusCode.BadGateway);
        body.Text("code").ShouldBe("modelFailed");
        body.Text("reason").ShouldBe("InvalidAnswer");
        provider.Requests.Count.ShouldBe(2);
        (await OrderApi.GetJsonAsync(client, OrderApi.OrdersPath)).GetArrayLength().ShouldBe(0);
    }

    [Test]
    public async Task A_failed_model_call_is_502_with_its_kind_and_stores_nothing()
    {
        using var client = await SignedInAsync(new FakeLlmProvider(new LLMProviderResponse { Success = false, Error = LlmProviderErrorTexts.RateLimitExceeded }));

        var response = await OrderApi.PostOrderAsync(client, "Schreib etwas.", verbatim: false, templateKey: null);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.StatusCode.ShouldBe(HttpStatusCode.BadGateway);
        body.Text("reason").ShouldBe("RateLimited");
        (await OrderApi.GetJsonAsync(client, OrderApi.OrdersPath)).GetArrayLength().ShouldBe(0);
    }

    [Test]
    public async Task The_owner_preference_reaches_the_model()
    {
        var provider = new ScriptedLlmProvider(PlanAnswers.Offer);
        using var client = await SignedInAsync(provider);

        await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(client, "Beratung", verbatim: false, templateKey: "offer"));

        provider.Requests.Single().Message.ShouldContain("Template chosen by the person: offer");
    }

    private const string ProfilePath = "/api/settings/profile";

    private string[] Files() =>
        Directory.Exists(_factory!.FilesRoot) ? Directory.GetFiles(_factory.FilesRoot).Select(path => Path.GetFileName(path)).ToArray() : [];

    private async Task<HttpClient> SignedInAsync(ILLMProvider? provider = null)
    {
        _factory = new PenninoApiFactory(services: services =>
        {
            OrderApi.Preview(new StubPreviewConverter())(services);
            if (provider is not null)
            {
                services.RemoveAll<ILlmProviderFactory>();
                services.AddSingleton<ILlmProviderFactory>(new FakeLlmProviderFactory(provider));
            }
        });
        return await _factory.CreateSignedInClientAsync();
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Klacks.Pennino.Api.Infrastructure.Documents;
using Klacks.Pennino.Api.Infrastructure.Files;
using Klacks.Pennino.Api.Infrastructure.Preview;
using Klacks.Pennino.Tests.Integration;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// The order path against the test database: order → draft → release bound to the shown hash → download of exactly those bytes
/// (acceptance points A2 to A7 and A9). All tests but A2 use a stub preview, so only A2 starts LibreOffice.
/// </summary>
[TestFixture]
public class OrderApiTests
{
    private const string PdfMagic = "%PDF";
    private const int PreviewLimitSeconds = 120;
    private const string WrongHash = "0000000000000000000000000000000000000000000000000000000000000000";

    private PenninoApiFactory _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _factory = new PenninoApiFactory(services: OrderApi.Preview(new StubPreviewConverter()));
        _client = await _factory.CreateSignedInClientAsync();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    [Category("LibreOffice")]
    public async Task A2_an_order_with_heading_bold_list_and_table_gives_a_draft_with_a_pdf_preview()
    {
        if (!File.Exists(PreviewSettings.DefaultSofficePath))
        {
            Assert.Ignore($"LibreOffice is not installed at {PreviewSettings.DefaultSofficePath}.");
        }

        using var factory = new PenninoApiFactory();
        using var client = await factory.CreateSignedInClientAsync();
        var watch = Stopwatch.StartNew();

        var draft = await OrderApi.CreateDraftAsync(client);
        var preview = await client.GetAsync(OrderApi.DraftsPath + draft.Id() + "/preview.pdf");
        var bytes = await preview.Content.ReadAsByteArrayAsync();

        watch.Elapsed.TotalSeconds.ShouldBeLessThan(PreviewLimitSeconds);
        draft.Text("state").ShouldBe("AwaitingRelease");
        draft.GetProperty("previewAvailable").GetBoolean().ShouldBeTrue();
        draft.Text("sha256").Length.ShouldBe(64);
        preview.StatusCode.ShouldBe(HttpStatusCode.OK);
        preview.Content.Headers.ContentType!.MediaType.ShouldBe("application/pdf");
        Encoding.ASCII.GetString(bytes, 0, PdfMagic.Length).ShouldBe(PdfMagic);
    }

    [Test]
    public async Task A3_nothing_can_be_downloaded_before_the_release()
    {
        var draft = await OrderApi.CreateDraftAsync(_client);

        var filings = await OrderApi.GetJsonAsync(_client, OrderApi.FilingsPath);
        var unknown = await _client.GetAsync($"{OrderApi.FilingsPath}/{Guid.NewGuid()}/download");
        var draftDownload = await _client.GetAsync(OrderApi.DraftsPath + draft.Id() + "/download");
        var draftWithDocxName = await _client.GetAsync(OrderApi.DraftsPath + draft.Id() + "/document.docx");

        filings.GetArrayLength().ShouldBe(0);
        unknown.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        draftDownload.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        draftWithDocxName.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task A4_a_release_with_a_wrong_hash_is_409_and_files_nothing()
    {
        var draft = await OrderApi.CreateDraftAsync(_client);

        var response = await OrderApi.ReleaseAsync(_client, draft.Id(), WrongHash);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(response)).ShouldBe("hashMismatch");
        (await OrderApi.GetJsonAsync(_client, OrderApi.FilingsPath)).GetArrayLength().ShouldBe(0);
        (await OrderApi.GetJsonAsync(_client, OrderApi.DraftsPath + draft.Id())).Text("state").ShouldBe("AwaitingRelease");
    }

    [Test]
    public async Task A5_a_release_with_the_shown_hash_downloads_exactly_the_released_bytes()
    {
        var draft = await OrderApi.CreateDraftAsync(_client);
        var shownHash = draft.Text("sha256");

        var release = await OrderApi.ReleaseAsync(_client, draft.Id(), shownHash.ToUpperInvariant());
        var filing = await release.Content.ReadFromJsonAsync<JsonElement>();
        var download = await _client.GetAsync($"{OrderApi.FilingsPath}/{filing.Id()}/download");
        var bytes = await download.Content.ReadAsByteArrayAsync();

        release.StatusCode.ShouldBe(HttpStatusCode.OK);
        download.StatusCode.ShouldBe(HttpStatusCode.OK);
        Convert.ToHexStringLower(SHA256.HashData(bytes)).ShouldBe(shownHash);
        Should.NotThrow(() => new OpenXmlValidationGate().EnsureValid(bytes));
        download.Content.Headers.ContentDisposition!.DispositionType.ShouldBe("attachment");
        download.Content.Headers.ContentDisposition.FileNameStar.ShouldStartWith("Brief_");
        download.Content.Headers.ContentDisposition.FileNameStar.ShouldEndWith(".docx");
        filing.Text("sha256").ShouldBe(shownHash);
        var released = await OrderApi.GetJsonAsync(_client, OrderApi.DraftsPath + draft.Id());
        released.Text("state").ShouldBe("Released");
        released.Text("filingId").ShouldBe(filing.Id());
        (await OrderApi.GetJsonAsync(_client, OrderApi.FilingsPath)).GetArrayLength().ShouldBe(1);
    }

    [Test]
    public async Task A5_a_second_release_of_the_same_draft_is_refused()
    {
        var draft = await OrderApi.CreateDraftAsync(_client);
        await OrderApi.ReleaseAsync(_client, draft.Id(), draft.Text("sha256"));

        var again = await OrderApi.ReleaseAsync(_client, draft.Id(), draft.Text("sha256"));

        again.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(again)).ShouldBe("notReleasable");
        (await OrderApi.GetJsonAsync(_client, OrderApi.FilingsPath)).GetArrayLength().ShouldBe(1);
    }

    [Test]
    public async Task A6_a_revision_makes_a_new_draft_and_the_old_one_can_no_longer_be_released()
    {
        var first = await OrderApi.CreateDraftAsync(_client);

        var revise = await OrderApi.PostMessageAsync(_client, first.Text("orderId"), "Neuer Text mit **Fettdruck**.");
        var second = (await OrderApi.TurnAsync(revise)).GetProperty("draft");
        var oldRelease = await OrderApi.ReleaseAsync(_client, first.Id(), first.Text("sha256"));
        var newRelease = await OrderApi.ReleaseAsync(_client, second.Id(), second.Text("sha256"));

        revise.StatusCode.ShouldBe(HttpStatusCode.Created);
        second.GetProperty("round").GetInt32().ShouldBe(2);
        second.Text("body").ShouldBe("Neuer Text mit **Fettdruck**.");
        (await OrderApi.GetJsonAsync(_client, OrderApi.DraftsPath + first.Id())).Text("state").ShouldBe("Superseded");
        oldRelease.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(oldRelease)).ShouldBe("notReleasable");
        newRelease.StatusCode.ShouldBe(HttpStatusCode.OK);
        var order = await OrderApi.GetJsonAsync(_client, $"{OrderApi.OrdersPath}/{first.Text("orderId")}");
        order.Text("state").ShouldBe("Released");
        order.GetProperty("messages").GetArrayLength().ShouldBe(2);
        order.GetProperty("drafts").GetArrayLength().ShouldBe(2);
    }

    [Test]
    public async Task A7_a_discarded_draft_cannot_be_released_and_shows_no_preview()
    {
        var draft = await OrderApi.CreateDraftAsync(_client);
        var previewBefore = await _client.GetAsync(OrderApi.DraftsPath + draft.Id() + "/preview.pdf");

        var discard = await _client.PostAsync(OrderApi.DraftsPath + draft.Id() + "/discard", null);
        var release = await OrderApi.ReleaseAsync(_client, draft.Id(), draft.Text("sha256"));
        var previewAfter = await _client.GetAsync(OrderApi.DraftsPath + draft.Id() + "/preview.pdf");
        var discardAgain = await _client.PostAsync(OrderApi.DraftsPath + draft.Id() + "/discard", null);

        previewBefore.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await previewBefore.Content.ReadAsByteArrayAsync()).ShouldBe(StubPreviewConverter.Pdf);
        discard.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await discard.Content.ReadFromJsonAsync<JsonElement>()).Text("state").ShouldBe("Discarded");
        release.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(release)).ShouldBe("notReleasable");
        previewAfter.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        discardAgain.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.GetJsonAsync(_client, OrderApi.FilingsPath)).GetArrayLength().ShouldBe(0);
    }

    [Test]
    public async Task M3_a_discard_deletes_the_files_of_that_draft_but_never_filed_bytes()
    {
        var filed = await OrderApi.CreateDraftAsync(_client);
        await OrderApi.ReleaseAsync(_client, filed.Id(), filed.Text("sha256"));
        var filedFiles = StoredFiles();
        var draft = await OrderApi.CreateDraftAsync(_client, "Ein zweiter Brief.");
        var withDraft = StoredFiles();

        var discard = await _client.PostAsync(OrderApi.DraftsPath + draft.Id() + "/discard", null);

        discard.StatusCode.ShouldBe(HttpStatusCode.OK);
        withDraft.Length.ShouldBe(filedFiles.Length + 2);
        StoredFiles().ShouldBe(filedFiles, ignoreOrder: true);
        var filing = (await OrderApi.GetJsonAsync(_client, OrderApi.FilingsPath))[0];
        var download = await _client.GetAsync($"{OrderApi.FilingsPath}/{filing.Id()}/download");
        download.StatusCode.ShouldBe(HttpStatusCode.OK);
        Convert.ToHexStringLower(SHA256.HashData(await download.Content.ReadAsByteArrayAsync())).ShouldBe(filed.Text("sha256"));
        (await discard.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("previewAvailable").GetBoolean().ShouldBeFalse();
    }

    [Test]
    public async Task M3_a_revision_deletes_the_files_of_the_superseded_draft()
    {
        var first = await OrderApi.CreateDraftAsync(_client);
        var before = StoredFiles();

        var second = (await OrderApi.TurnAsync(await OrderApi.PostMessageAsync(_client, first.Text("orderId"), "Neuer Text."))).GetProperty("draft");
        var preview = await _client.GetAsync(OrderApi.DraftsPath + first.Id() + "/preview.pdf");

        before.Length.ShouldBe(2);
        StoredFiles().Length.ShouldBe(2);
        StoredFiles().ShouldNotContain(before[0]);
        StoredFiles().ShouldNotContain(before[1]);
        preview.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await OrderApi.GetJsonAsync(_client, OrderApi.DraftsPath + first.Id())).GetProperty("previewAvailable").GetBoolean().ShouldBeFalse();
        (await OrderApi.ReleaseAsync(_client, second.Id(), second.Text("sha256"))).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task A9_a_draft_survives_a_restart_on_the_same_database_and_files()
    {
        var filesRoot = Path.Combine(Path.GetTempPath(), $"pennino-restart-files-{Guid.NewGuid():N}");
        var settings = new Dictionary<string, string?> { [FileStoreSettings.RootKey] = filesRoot };
        try
        {
            JsonElement draft;
            using (var before = new PenninoApiFactory(settings: settings, services: OrderApi.Preview(new StubPreviewConverter())))
            using (var client = await before.CreateSignedInClientAsync())
            {
                draft = await OrderApi.CreateDraftAsync(client);
            }

            using var after = new PenninoApiFactory(settings: settings, services: OrderApi.Preview(new StubPreviewConverter(fail: true)));
            using var restarted = await after.CreateSignedInClientAsync();
            var reread = await OrderApi.GetJsonAsync(restarted, OrderApi.DraftsPath + draft.Id());
            var preview = await restarted.GetAsync(OrderApi.DraftsPath + draft.Id() + "/preview.pdf");
            var release = await OrderApi.ReleaseAsync(restarted, draft.Id(), reread.Text("sha256"));
            var filing = await release.Content.ReadFromJsonAsync<JsonElement>();
            var bytes = await restarted.GetByteArrayAsync($"{OrderApi.FilingsPath}/{filing.Id()}/download");

            reread.Text("state").ShouldBe("AwaitingRelease");
            reread.Text("sha256").ShouldBe(draft.Text("sha256"));
            preview.StatusCode.ShouldBe(HttpStatusCode.OK);
            release.StatusCode.ShouldBe(HttpStatusCode.OK);
            Convert.ToHexStringLower(SHA256.HashData(bytes)).ShouldBe(draft.Text("sha256"));
        }
        finally
        {
            if (Directory.Exists(filesRoot))
            {
                Directory.Delete(filesRoot, recursive: true);
            }
        }
    }

    [Test]
    public async Task A_failed_preview_still_gives_a_releasable_draft_without_preview()
    {
        using var factory = new PenninoApiFactory(services: OrderApi.Preview(new StubPreviewConverter(fail: true)));
        using var client = await factory.CreateSignedInClientAsync();

        var draft = await OrderApi.CreateDraftAsync(client);
        var preview = await client.GetAsync(OrderApi.DraftsPath + draft.Id() + "/preview.pdf");
        var release = await OrderApi.ReleaseAsync(client, draft.Id(), draft.Text("sha256"));

        draft.GetProperty("previewAvailable").GetBoolean().ShouldBeFalse();
        preview.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        release.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task A_released_order_takes_no_revision()
    {
        var draft = await OrderApi.CreateDraftAsync(_client);
        await OrderApi.ReleaseAsync(_client, draft.Id(), draft.Text("sha256"));

        var revise = await _client.PostAsJsonAsync($"{OrderApi.OrdersPath}/{draft.Text("orderId")}/messages", new { text = "Noch etwas" });

        revise.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(revise)).ShouldBe("orderReleased");
    }

    [Test]
    public async Task An_order_for_the_model_without_a_configured_model_is_409_and_stores_nothing()
    {
        var response = await OrderApi.PostOrderAsync(_client, "Schreib eine Kündigung.", verbatim: false, templateKey: null);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(response)).ShouldBe("noModel");
        (await OrderApi.GetJsonAsync(_client, OrderApi.OrdersPath)).GetArrayLength().ShouldBe(0);
    }

    [Test]
    public async Task Unknown_template_empty_text_and_oversized_text_are_400()
    {
        var unknownTemplate = await OrderApi.PostOrderAsync(_client, "x", templateKey: "invoice");
        var verbatimOffer = await OrderApi.PostOrderAsync(_client, "x", templateKey: "offer");
        var verbatimWithoutTemplate = await OrderApi.PostOrderAsync(_client, "x", templateKey: null);
        var unknownPreference = await OrderApi.PostOrderAsync(_client, "x", verbatim: false, templateKey: "invoice");
        var emptyText = await OrderApi.PostOrderAsync(_client, "  ");
        var longText = await OrderApi.PostOrderAsync(_client, new string('x', 20001));
        var longField = await _client.PostAsJsonAsync(OrderApi.OrdersPath, new { text = "x", verbatim = true, templateKey = new string('x', 51) });

        foreach (var refused in new[] { unknownTemplate, verbatimOffer, verbatimWithoutTemplate, unknownPreference })
        {
            refused.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await OrderApi.CodeOf(refused)).ShouldBe("unknownTemplate");
        }

        emptyText.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await OrderApi.CodeOf(emptyText)).ShouldBe("emptyText");
        longText.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        longField.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await OrderApi.GetJsonAsync(_client, OrderApi.OrdersPath)).GetArrayLength().ShouldBe(0);
    }

    [Test]
    public async Task The_order_list_shows_the_latest_draft_and_the_templates_list_the_catalogue()
    {
        var draft = await OrderApi.CreateDraftAsync(_client);

        var orders = await OrderApi.GetJsonAsync(_client, OrderApi.OrdersPath);
        var templates = await OrderApi.GetJsonAsync(_client, "/api/templates");

        orders.GetArrayLength().ShouldBe(1);
        orders[0].GetProperty("latestDraft").Id().ShouldBe(draft.Id());
        orders[0].Text("subject").ShouldBe("Kündigung");
        templates.EnumerateArray().Select(template => template.Text("key")).ShouldBe(["letter", "offer", "note", "markdown", "sheet", "slides"]);
        templates[0].Text("nameKey").ShouldBe("templates.letter.name");
        templates[3].Text("format").ShouldBe("Markdown");
        templates[4].Text("format").ShouldBe("Xlsx");
        templates[1].GetProperty("verbatimAllowed").GetBoolean().ShouldBeFalse();
        templates[4].GetProperty("verbatimAllowed").GetBoolean().ShouldBeFalse();
        templates[5].Text("format").ShouldBe("Pptx");
        templates[5].GetProperty("verbatimAllowed").GetBoolean().ShouldBeFalse();
    }

    [Test]
    public async Task An_unknown_draft_or_order_is_404()
    {
        (await _client.GetAsync(OrderApi.DraftsPath + Guid.NewGuid())).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await _client.GetAsync($"{OrderApi.OrdersPath}/{Guid.NewGuid()}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var release = await OrderApi.ReleaseAsync(_client, Guid.NewGuid().ToString(), WrongHash);
        release.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await OrderApi.CodeOf(release)).ShouldBe("notFound");
        var revise = await _client.PostAsJsonAsync($"{OrderApi.OrdersPath}/{Guid.NewGuid()}/messages", new { text = "x" });
        revise.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private string[] StoredFiles() =>
        Directory.Exists(_factory.FilesRoot) ? Directory.GetFiles(_factory.FilesRoot).Select(path => Path.GetFileName(path)).ToArray() : [];
}

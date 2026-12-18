// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Tests.Integration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// Filling in Distill placeholders through <c>POST api/drafts/{id}/placeholders</c> against the test database: the draft lists its open
/// placeholders, the fill is bound to the shown SHA-256, makes the files again in place (same draft, new hash, old files gone), refuses
/// bad values and released drafts, and never writes a value to the log.
/// </summary>
[TestFixture]
public class PlaceholderApiTests
{
    private const string LetterText = "Liebe NAME-0001-1\n\nNAME-0001 schreibt an MAIL-0001. NAME-0001s Termin, TEL-0001.";
    private const string FullName = "Anna Platzhalter-Testwert";
    private const string FirstName = "Annatestwert";
    private const string Mail = "anna_test@example.ch";
    private const string Phone = "+41 44 000 00 00";

    private PenninoApiFactory _factory = null!;
    private HttpClient _client = null!;
    private TextCapturingLogger _log = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _log = new TextCapturingLogger();
        _factory = new PenninoApiFactory(services: services =>
        {
            OrderApi.Preview(new StubPreviewConverter())(services);
            services.AddSingleton<ILoggerProvider>(_log);
            services.AddLogging(logging => logging.AddFilter<TextCapturingLogger>(null, LogLevel.Trace));
        });
        _client = await _factory.CreateSignedInClientAsync();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
        _log.Dispose();
    }

    [Test]
    public async Task A_draft_lists_its_open_placeholders_once_each_in_order()
    {
        var draft = await OrderApi.CreateDraftAsync(_client, LetterText);

        Placeholders(draft).ShouldBe(["NAME-0001-1", "NAME-0001", "MAIL-0001", "TEL-0001"]);
    }

    [Test]
    public async Task Filling_in_replaces_every_occurrence_renders_again_in_place_and_the_old_hash_is_no_longer_releasable()
    {
        var draft = await OrderApi.CreateDraftAsync(_client, LetterText);
        var filesBefore = Directory.GetFiles(_factory.FilesRoot).Order().ToList();

        var response = await FillAsync(draft, ("NAME-0001", FullName), ("NAME-0001-1", FirstName), ("MAIL-0001", Mail), ("TEL-0001", Phone));
        var filled = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        filled.Id().ShouldBe(draft.Id());
        filled.GetProperty("round").GetInt32().ShouldBe(draft.GetProperty("round").GetInt32());
        filled.Text("sha256").ShouldNotBe(draft.Text("sha256"));
        Placeholders(filled).ShouldBeEmpty();
        filled.Text("body").ShouldBe($"Liebe {FirstName}\n\n{FullName} schreibt an anna\\_test@example.ch. {FullName}s Termin, {Phone}.");
        var filesAfter = Directory.GetFiles(_factory.FilesRoot).Order().ToList();
        filesAfter.Count.ShouldBe(filesBefore.Count);
        filesAfter.Intersect(filesBefore).ShouldBeEmpty();

        var stale = await OrderApi.ReleaseAsync(_client, draft.Id(), draft.Text("sha256"));
        stale.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(stale)).ShouldBe("hashMismatch");

        var release = await OrderApi.ReleaseAsync(_client, draft.Id(), filled.Text("sha256"));
        release.StatusCode.ShouldBe(HttpStatusCode.OK);
        var filing = await release.Content.ReadFromJsonAsync<JsonElement>();
        var bytes = await _client.GetByteArrayAsync($"{OrderApi.FilingsPath}/{filing.Id()}/download");
        var xml = PackageText(bytes);
        DraftPlaceholders.Contains(xml).ShouldBeFalse();
        xml.ShouldContain(Mail);
        xml.ShouldContain(FullName + "s Termin");
    }

    [Test]
    public async Task A_partial_fill_leaves_the_other_placeholders_open_and_the_same_values_cannot_be_filled_twice()
    {
        var draft = await OrderApi.CreateDraftAsync(_client, LetterText);

        var first = await (await FillAsync(draft, ("NAME-0001", FullName))).Content.ReadFromJsonAsync<JsonElement>();
        var again = await FillAsync(first, ("NAME-0001", FullName));

        Placeholders(first).ShouldBe(["NAME-0001-1", "MAIL-0001", "TEL-0001"]);
        again.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await OrderApi.CodeOf(again)).ShouldBe("placeholderValueInvalid");
    }

    [Test]
    public async Task A_wrong_hash_a_bad_value_and_an_unknown_draft_change_nothing()
    {
        var draft = await OrderApi.CreateDraftAsync(_client, LetterText);

        var wrongHash = await _client.PostAsJsonAsync(
            OrderApi.DraftsPath + draft.Id() + "/placeholders",
            new { sha256 = new string('0', 64), values = new Dictionary<string, string> { ["NAME-0001"] = FullName } });
        var lineBreak = await FillAsync(draft, ("NAME-0001", "Anna\nMuster"));
        var unknownToken = await FillAsync(draft, ("NAME-0009", FullName));
        var unknownDraft = await _client.PostAsJsonAsync(
            OrderApi.DraftsPath + Guid.NewGuid() + "/placeholders",
            new { sha256 = draft.Text("sha256"), values = new Dictionary<string, string> { ["NAME-0001"] = FullName } });

        wrongHash.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(wrongHash)).ShouldBe("hashMismatch");
        lineBreak.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await OrderApi.CodeOf(unknownToken)).ShouldBe("placeholderValueInvalid");
        unknownDraft.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var stored = await OrderApi.GetJsonAsync(_client, OrderApi.DraftsPath + draft.Id());
        stored.Text("sha256").ShouldBe(draft.Text("sha256"));
        stored.Text("body").ShouldBe(LetterText);
    }

    [Test]
    public async Task A_released_draft_cannot_be_filled_in()
    {
        var draft = await OrderApi.CreateDraftAsync(_client, LetterText);
        await OrderApi.ReleaseAsync(_client, draft.Id(), draft.Text("sha256"));

        var response = await FillAsync(draft, ("NAME-0001", FullName));

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(response)).ShouldBe("notFillable");
    }

    [Test]
    public async Task A_markdown_draft_takes_the_value_as_typed()
    {
        var draft = await OrderApi.CreateDraftAsync(_client, "# Ticket\n\nVon NAME-0001 an MAIL-0001", "markdown");

        var filled = await (await FillAsync(draft, ("NAME-0001", FullName), ("MAIL-0001", Mail))).Content.ReadFromJsonAsync<JsonElement>();

        filled.Text("body").ShouldBe($"# Ticket\n\nVon {FullName} an {Mail}\n");
        Placeholders(filled).ShouldBeEmpty();
    }

    [Test]
    public async Task The_order_list_shows_the_filled_subject()
    {
        var draft = await OrderApi.CreateDraftAsync(_client, "Notiz für NAME-0001\n\nText", "note");

        await FillAsync(draft, ("NAME-0001", FullName));

        var orders = await OrderApi.GetJsonAsync(_client, OrderApi.OrdersPath);
        orders.EnumerateArray().Single().Text("subject").ShouldBe($"Notiz für {FullName}");
    }

    [Test]
    public async Task No_value_reaches_the_log()
    {
        var draft = await OrderApi.CreateDraftAsync(_client, LetterText);

        var filled = await (await FillAsync(draft, ("NAME-0001", FullName), ("NAME-0001-1", FirstName))).Content.ReadFromJsonAsync<JsonElement>();
        await FillAsync(filled, ("MAIL-0001", "Bad\nValue " + Mail));
        await FillAsync(filled, ("NAME-0009", Phone));

        _log.Entries.ShouldNotBeEmpty();
        _log.Entries.ShouldAllBe(entry => !entry.Contains(FullName) && !entry.Contains(FirstName) && !entry.Contains(Mail) && !entry.Contains(Phone));
    }

    private Task<HttpResponseMessage> FillAsync(JsonElement draft, params (string Token, string Value)[] values) =>
        _client.PostAsJsonAsync(
            OrderApi.DraftsPath + draft.Id() + "/placeholders",
            new { sha256 = draft.Text("sha256"), values = values.ToDictionary(pair => pair.Token, pair => pair.Value) });

    private static List<string> Placeholders(JsonElement draft) =>
        draft.GetProperty("placeholders").EnumerateArray().Select(item => item.GetString()!).ToList();

    private static string PackageText(byte[] bytes)
    {
        using var archive = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        var text = new StringBuilder();
        foreach (var entry in archive.Entries.Where(entry => entry.FullName.EndsWith(".xml", StringComparison.Ordinal)))
        {
            using var reader = new StreamReader(entry.Open());
            text.Append(reader.ReadToEnd());
        }

        return text.ToString();
    }
}

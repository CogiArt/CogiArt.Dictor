// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using CogiArt.Common.Api.AboutMe;
using CogiArt.Common.Api.Llm.Settings;
using CogiArt.Dictor.Api.Presentation.Constants;
using CogiArt.Dictor.Tests.AboutMe;
using CogiArt.Dictor.Tests.Attachments;
using CogiArt.Dictor.Tests.Integration;
using CogiArt.Dictor.Tests.Llm;
using DocumentFormat.OpenXml.Packaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// What a model in the cloud gets of names and addresses Dictor knows, read behind the library's real factory and client, and that the
/// finished letter holds the real ones. All values are invented.
/// </summary>
[TestFixture]
public partial class CloudModelMaskingApiTests
{
    private const string Recipient = "Frau Änni Müsterli\nIm Chratz 5\n3997 Musterfeld";
    private const string OpenLetter =
        """{"action":"draft","templateKey":"letter","language":"de","fields":{"recipient":"Frau Änni Müsterli\nIm Chratz 5\n3997 Musterfeld","subject":"Einladung","salutation":"Sehr geehrte Frau Müsterli","closing":"Freundliche Grüsse"},"body":"Gerne lade ich Sie ein, Frau Müsterli."}""";

    private const string InventedCode =
        """{"action":"draft","templateKey":"letter","language":"de","fields":{"recipient":"XNAME-0099","subject":"Einladung","salutation":"Guten Tag XNAME-0099","closing":"Freundliche Grüsse"},"body":"Text."}""";

    private DictorApiFactory _factory = null!;
    private HttpClient _client = null!;
    private RecordingCloudModel _model = null!;
    private MarkerAboutMeReader _house = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _model = new RecordingCloudModel();
        _house = new MarkerAboutMeReader { Now = AboutMeDetails.Empty };
        _factory = new DictorApiFactory(services: services =>
        {
            OrderApi.Preview(new StubPreviewConverter())(services);
            _model.Register(services);
            services.RemoveAll<IAboutMeReader>();
            services.AddSingleton<IAboutMeReader>(_house);
        });
        _client = await _factory.CreateSignedInClientAsync();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
        _model.Dispose();
    }

    [Test]
    public async Task The_owners_own_details_in_an_order_reach_the_model_as_codes_also_in_the_second_attempt()
    {
        await RecordingCloudModel.ChooseAsync(_client);
        (await _client.PutAsJsonAsync("/api/settings/profile", new { sender = "Zoë Beispül\nIm Winkel 7\n3998 Musterwil", place = "Musterwil", signature = "Zoë Beispül", language = "de" }))
            .EnsureSuccessStatusCode();
        _model.Steps.Enqueue(PlanAnswers.UnknownTemplate);
        _model.Steps.Enqueue(PlanAnswers.Question);

        await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, "Ich, Zoë Beispül, Im Winkel 7, 3998 Musterwil, kündige. Gruss Beispül", verbatim: false));

        _model.Sent.Count.ShouldBe(2);
        foreach (var sent in _model.Sent)
        {
            sent.ShouldContain("XNAME-0001, XADDR-0001, XADDR-0002 Musterwil, kündige.");
            NotReadable(sent, "Zoë", "Beispül", "Im Winkel", "3998");
        }
    }

    [Test]
    public async Task A_revision_sends_the_recipient_as_codes_and_the_letter_holds_the_real_one()
    {
        await RecordingCloudModel.ChooseAsync(_client);
        _model.Steps.Enqueue(OpenLetter);
        var turn = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, "Lade die Nachbarin ein.", verbatim: false));
        _model.Steps.Enqueue(
            """{"action":"draft","templateKey":"letter","language":"de","fields":{"recipient":"Frau XNAME-0001\nXADDR-0001\n3997 Musterfeld","subject":"Einladung","salutation":"Sehr geehrte Frau XNAME-0001B","closing":"Herzlich, auch an XNAME-0001A"},"body":"Kommen Sie, Frau XNAME-0001B?"}""");

        var revised = await OrderApi.PostMessageAsync(_client, turn.Text("orderId"), "Kürzer, und grüsse Änni.");

        revised.EnsureSuccessStatusCode();
        var sent = _model.Sent.Last();
        sent.ShouldContain("<previous_draft>");
        sent.ShouldContain("Frau XNAME-0001");
        sent.ShouldContain("Frau XNAME-0001B");
        sent.ShouldContain("Musterfeld");
        NotReadable(sent, "Änni", "Müsterli", "Im Chratz");
        var fields = (await revised.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("draft").GetProperty("fields");
        fields.Text("recipient").ShouldBe(Recipient);
        fields.Text("salutation").ShouldBe("Sehr geehrte Frau Müsterli");
        fields.Text("closing").ShouldBe("Herzlich, auch an Änni");
        var letter = LatestLetterText();
        letter.ShouldContain("Änni Müsterli");
        letter.ShouldContain("Kommen Sie, Frau Müsterli?");
        Code().IsMatch(letter).ShouldBeFalse(letter);
    }

    [Test]
    public async Task A_recipient_of_an_earlier_order_is_a_code_in_the_next_one()
    {
        await RecordingCloudModel.ChooseAsync(_client);
        _model.Steps.Enqueue(OpenLetter);
        await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, "Lade die Nachbarin ein.", verbatim: false));
        _model.Steps.Enqueue("""{"action":"question","question":"Was soll ich XNAME-0001 schreiben?"}""");

        var turn = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, "Schreib an Änni Müsterli.", verbatim: false));

        _model.Sent.Last().ShouldContain("Schreib an XNAME-0001.");
        turn.Text("question").ShouldBe("Was soll ich Änni Müsterli schreiben?");
    }

    [Test]
    public async Task The_family_name_of_whom_an_earlier_email_addressed_is_a_code_in_the_next_order()
    {
        await RecordingCloudModel.ChooseAsync(_client);
        _model.Steps.Enqueue("""{"action":"draft","templateKey":"markdown","language":"de","fields":{"title":"Termin"},"body":"Betreff: Termin\n\nSehr geehrte Frau Müsterli\n\nGerne am Montag."}""");
        await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, "Bestätige der Nachbarin den Termin per Mail.", verbatim: false));
        _model.Steps.Enqueue("""{"action":"question","question":"Was soll ich XNAME-0001 schreiben?"}""");

        var turn = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, "Schreib der Müsterli.", verbatim: false));

        _model.Sent.Last().ShouldContain("Schreib der XNAME-0001.");
        turn.Text("question").ShouldBe("Was soll ich Müsterli schreiben?");
    }

    [TestCase(InventedCode)]
    [TestCase("""{"action":"question","question":"Wohnt XNAME-0099 noch dort?"}""")]
    public async Task An_invented_code_gets_one_more_attempt_and_is_then_refused_with_nothing_stored(string answer)
    {
        await RecordingCloudModel.ChooseAsync(_client);
        _model.Steps.Enqueue(answer);
        _model.Steps.Enqueue(answer);

        var response = await OrderApi.PostOrderAsync(_client, "Schreib an +41 44 555 01 23.", verbatim: false);

        response.StatusCode.ShouldBe(HttpStatusCode.BadGateway);
        (await response.Content.ReadFromJsonAsync<JsonElement>()).Text("reason").ShouldBe("UnknownCode");
        _model.Sent.Count.ShouldBe(2);
        _model.Sent.Last().ShouldContain("never make one up");
        await using var context = TestDatabase.CreateContext();
        context.Orders.ShouldBeEmpty();
        context.Drafts.ShouldBeEmpty();
    }

    [Test]
    public async Task A_connected_house_that_was_never_read_stops_the_order_before_anything_is_sent()
    {
        _house.Now = new AboutMeDetails(new Dictionary<AboutMeKind, IReadOnlyList<string>>(), unreachable: true);
        await RecordingCloudModel.ChooseAsync(_client);

        var response = await OrderApi.PostOrderAsync(_client, "Schreib an Änni Müsterli.", verbatim: false);

        response.StatusCode.ShouldBe(HttpStatusCode.BadGateway);
        (await response.Content.ReadFromJsonAsync<JsonElement>()).Text("reason").ShouldBe("OwnValuesUnknown");
        _model.Sent.ShouldBeEmpty();
    }

    [Test]
    public async Task What_the_house_gives_for_the_letterhead_reaches_the_model_as_codes_only()
    {
        _house.Now = new AboutMeDetails(new Dictionary<AboutMeKind, IReadOnlyList<string>>
        {
            [AboutMeKind.FirstName] = ["Zoë"], [AboutMeKind.LastName] = ["Beispül"], [AboutMeKind.CallName] = ["Zozo"], [AboutMeKind.PostalCode] = ["3998"],
        });
        await RecordingCloudModel.ChooseAsync(_client);
        _model.Steps.Enqueue("""{"action":"question","question":"XNAME-0002, an wen?"}""");

        var turn = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, "Zoë Beispül aus 3998 Musterwil sagt ab.", verbatim: false));

        turn.Text("question").ShouldBe("Zozo, an wen?");
        _model.AllSent.ShouldContain("XNAME-0001 aus XADDR-0001 Musterwil sagt ab.");
        NotReadable(_model.AllSent, "Zoë", "Beispül", "Zozo", "3998");
    }

    [Test]
    public async Task An_attachment_and_its_file_name_reach_the_model_as_codes()
    {
        await RecordingCloudModel.ChooseAsync(_client);
        (await _client.PutAsJsonAsync("/api/settings/profile", new { sender = "Zoë Beispül\nIm Winkel 7\n3998 Musterwil", place = "Musterwil", signature = "Zoë Beispül", language = "de" }))
            .EnsureSuccessStatusCode();
        _model.Steps.Enqueue(PlanAnswers.Question);
        using var form = new MultipartFormDataContent { { new StringContent("Antworte darauf."), "text" }, { new StringContent("false"), "verbatim" } };
        form.Add(new ByteArrayContent(AttachmentFixtures.Utf8("Mieterin: Zoë Beispül, Im Winkel 7, kündigt per Ende März.")), AttachmentRequestLimits.FilesFieldName, "Brief-Beispül.txt");

        await OrderApi.TurnAsync(await _client.PostAsync(OrderApi.OrdersPath, form));

        _model.AllSent.ShouldContain("kündigt per Ende März.");
        NotReadable(_model.AllSent, "Zoë", "Beispül", "Im Winkel");
    }

    [Test]
    public async Task A_whole_name_behind_a_form_of_address_is_shortened_in_the_finished_letter()
    {
        await RecordingCloudModel.ChooseAsync(_client);
        _model.Steps.Enqueue(OpenLetter);
        await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, "Lade die Nachbarin ein.", verbatim: false));
        _model.Steps.Enqueue(
            """{"action":"draft","templateKey":"letter","language":"de","fields":{"recipient":"Frau XNAME-0001\nXADDR-0001\n3997 Musterfeld","subject":"Dank","salutation":"Sehr geehrte Frau XNAME-0001","closing":"Herzlich"},"body":"Danke."}""");

        var turn = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, "Danke Änni Müsterli, Im Chratz 5.", verbatim: false));

        turn.GetProperty("draft").GetProperty("fields").Text("salutation").ShouldBe("Sehr geehrte Frau Müsterli");
    }

    [TestCase("Schreib Änni Müsterli eine Mail.", "Sehr geehrte Frau Müsterli,")]
    [TestCase("Mail an Änni Müsterli, beginne mit: Sehr geehrte Frau Änni Müsterli", "Sehr geehrte Frau Änni Müsterli,")]
    public async Task A_whole_name_in_the_salutation_of_an_email_is_shortened_unless_the_order_gives_it(string order, string expected)
    {
        await RecordingCloudModel.ChooseAsync(_client);
        _model.Steps.Enqueue(OpenLetter);
        await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, "Lade die Nachbarin ein.", verbatim: false));
        _model.Steps.Enqueue(
            """{"action":"draft","templateKey":"markdown","language":"de","fields":{"title":"Dank"},"body":"Betreff: Dank\n\nSehr geehrte Frau XNAME-0001,\n\nDanke, Frau XNAME-0001."}""");

        var turn = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, order, verbatim: false, templateKey: "markdown"));

        turn.GetProperty("draft").Text("body").ShouldBe($"Betreff: Dank\n\n{expected}\n\nDanke, Frau Änni Müsterli.\n");
    }

    [Test]
    public async Task A_whole_name_the_model_wrote_readable_stays()
    {
        await RecordingCloudModel.ChooseAsync(_client);
        _model.Steps.Enqueue(OpenLetter.Replace("Sehr geehrte Frau Müsterli", "Sehr geehrte Frau Änni Müsterli", StringComparison.Ordinal));

        var turn = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, "Brief an Änni Müsterli, Nachbarin.", verbatim: false));

        turn.GetProperty("draft").GetProperty("fields").Text("salutation").ShouldBe("Sehr geehrte Frau Änni Müsterli");
    }

    [Test]
    public async Task Dictors_own_texts_and_the_placeholders_of_auditus_are_not_replaced()
    {
        await RecordingCloudModel.ChooseAsync(_client);
        _model.Steps.Enqueue(PlanAnswers.Question);

        await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, "Schreib an NAME-0001-1, MAIL-0001 und REF-0002.", verbatim: false));

        _model.AllSent.ShouldContain("Schreib an NAME-0001-1, MAIL-0001 und REF-0002.");
        Code().Matches(_model.AllSent).Select(match => match.Value).ShouldBeEmpty();
    }

    [Test]
    public async Task A_model_on_the_own_device_gets_the_text_as_it_is()
    {
        await RecordingCloudModel.ChooseAsync(_client, LlmProviderIds.Ollama);
        _model.Steps.Enqueue(OpenLetter);
        await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, "Lade die Nachbarin ein.", verbatim: false));
        _model.Steps.Enqueue(PlanAnswers.Question);

        await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, "Schreib an Änni Müsterli.", verbatim: false));

        _model.AllSent.ShouldContain("Schreib an Änni Müsterli.");
        Code().IsMatch(_model.AllSent).ShouldBeFalse();
    }

    private static void NotReadable(string sent, params string[] values)
    {
        foreach (var value in values)
        {
            sent.ShouldNotContain(value);
            sent.ShouldNotContain(JsonSerializer.Serialize(value).Trim('"'));
        }
    }

    private string LatestLetterText()
    {
        var path = Directory.EnumerateFiles(_factory.FilesRoot, "*.docx", SearchOption.AllDirectories).OrderByDescending(File.GetLastWriteTimeUtc).First();
        using var document = WordprocessingDocument.Open(path, false);
        return document.MainDocumentPart!.Document!.InnerText;
    }

    [GeneratedRegex(@"X(?:NAME|MAIL|TEL|URL|IBAN|AHV|REF|ADDR)-\d{4}")]
    private static partial Regex Code();
}

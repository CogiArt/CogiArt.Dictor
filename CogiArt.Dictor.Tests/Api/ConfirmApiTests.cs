// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CogiArt.Common.Api.Auth;
using CogiArt.Common.Api.Confirm;
using CogiArt.Common.Api.Llm.Providers;
using CogiArt.Dictor.Api.Application.Confirm;
using CogiArt.Dictor.Api.Presentation.Hosting;
using CogiArt.Dictor.Tests.Integration;
using CogiArt.Dictor.Tests.Llm;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Net.Http.Headers;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// The confirmation in a window of Dictor's own (<c>api/common/confirm/{reference}</c>): a release files exactly the shown draft, and the
/// consent for values typed in lets a page that shows several apps send one revision of exactly the shown draft. A draft that changed
/// meanwhile gives 409 and nothing happens.
/// </summary>
[TestFixture]
public class ConfirmApiTests
{
    private const string FrameOrigin = "https://apps.example.org";
    private const string ConfirmPath = "/api/common/confirm/";
    private const string RealName = "Anna Einsetzwert";
    private const string Letter =
        """{"action":"draft","templateKey":"letter","language":"de","fields":{"recipient":"NAME-0001\nSeestrasse 5\n8002 Zürich","subject":"Termin","salutation":"Guten Tag","closing":"Freundliche Grüsse"},"body":"Der Termin mit NAME-0001 und NAME-0002 steht."}""";

    private ScriptedLlmProvider _provider = null!;
    private DictorApiFactory _factory = null!;
    private HttpClient _client = null!;
    private string _ownOrigin = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _provider = new ScriptedLlmProvider(Letter);
        _factory = new DictorApiFactory(
            settings: new Dictionary<string, string?> { [DictorHostingSettings.FrameOriginsKey + ":0"] = FrameOrigin },
            services: services =>
            {
                OrderApi.Preview(new StubPreviewConverter())(services);
                services.RemoveAll<ILlmProviderFactory>();
                services.AddSingleton<ILlmProviderFactory>(new FakeLlmProviderFactory(_provider));
            });
        _client = await _factory.CreateSignedInClientAsync();
        _ownOrigin = _client.BaseAddress!.GetLeftPart(UriPartial.Authority);
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task The_release_shows_the_whole_draft_and_files_it_once()
    {
        var (_, draft) = await CreateAsync();
        var reference = DictorConfirmSource.DraftPrefix + draft.Id();

        var shown = await ShowAsync(reference);
        var text = shown.Text("text");
        foreach (var part in new[] { "Termin", "Seestrasse 5", "Der Termin mit NAME-0001 und NAME-0002 steht.", "NAME-0001, NAME-0002" })
        {
            text.ShouldContain(part);
        }

        (await StateAsync(draft)).ShouldBe("AwaitingRelease");
        (await ConfirmAsync(reference, shown)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await StateAsync(draft)).ShouldBe("Released");
        var filing = (await OrderApi.GetJsonAsync(_client, "/api/filings")).EnumerateArray().ShouldHaveSingleItem();
        filing.Text("sha256").ShouldBe(draft.Text("sha256"));
        (await ConfirmAsync(reference, shown)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await _client.GetAsync(ConfirmPath + reference)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task The_texts_follow_the_language_the_page_shows()
    {
        var (_, draft) = await CreateAsync();
        var address = ConfirmPath + DictorConfirmSource.DraftPrefix + draft.Id();
        using var request = new HttpRequestMessage(HttpMethod.Get, address);
        request.Headers.Add(KcConfirmRoutes.LanguageHeader, "de");

        using var answer = await _client.SendAsync(request);

        (await answer.Content.ReadFromJsonAsync<JsonElement>()).Text("title").ShouldBe("Diesen Entwurf freigeben?");
    }

    [Test]
    public async Task A_draft_that_changed_since_it_was_shown_is_not_released()
    {
        var (_, draft) = await CreateAsync();
        var reference = DictorConfirmSource.DraftPrefix + draft.Id();
        var shown = await ShowAsync(reference);
        await FillAsync(draft, "NAME-0001");

        (await ConfirmAsync(reference, shown)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        (await StateAsync(draft)).ShouldBe("AwaitingRelease");
        (await ConfirmAsync(reference, await ShowAsync(reference))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task The_yes_is_taken_from_the_own_page_alone()
    {
        var (orderId, draft) = await CreateAsync();
        await FillAsync(draft, "NAME-0001");

        foreach (var reference in new[] { DictorConfirmSource.DraftPrefix + draft.Id(), DictorConfirmSource.ValuesPrefix + orderId })
        {
            From(_ownOrigin);
            var shown = await ShowAsync(reference);
            From(FrameOrigin);
            ShouldNameTheOwnPage(await ConfirmAsync(reference, shown));
        }

        (await StateAsync(draft)).ShouldBe("AwaitingRelease");
        ShouldNameTheOwnPage(await ReviseAsync(orderId, agreed: true));
    }

    [Test]
    public async Task The_consent_lets_the_shared_page_send_one_revision()
    {
        var (orderId, draft) = await CreateAsync();
        await FillAsync(draft, "NAME-0001");
        var reference = DictorConfirmSource.ValuesPrefix + orderId;
        var calls = _provider.Requests.Count;

        From(FrameOrigin);
        (await OrderApi.CodeOf(await ReviseAsync(orderId, agreed: false))).ShouldBe("insertedValuesConfirm");
        ShouldNameTheOwnPage(await ReviseAsync(orderId, agreed: true));
        From(_ownOrigin);
        var shown = await ShowAsync(reference);
        shown.Text("text").ShouldContain(RealName);
        (await ConfirmAsync(reference, shown)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        _provider.Requests.Count.ShouldBe(calls);

        From(FrameOrigin);
        await OrderApi.TurnAsync(await ReviseAsync(orderId, agreed: true));
        _provider.Requests.Count.ShouldBeGreaterThan(calls);
        calls = _provider.Requests.Count;

        ShouldNameTheOwnPage(await ReviseAsync(orderId, agreed: true));
        _provider.Requests.Count.ShouldBe(calls);
    }

    [Test]
    public async Task The_consent_holds_for_the_shown_draft_only()
    {
        var (orderId, draft) = await CreateAsync();
        var filled = await FillAsync(draft, "NAME-0001");
        var reference = DictorConfirmSource.ValuesPrefix + orderId;
        var shown = await ShowAsync(reference);
        (await ConfirmAsync(reference, shown)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await FillAsync(filled, "NAME-0002");
        var calls = _provider.Requests.Count;

        (await ConfirmAsync(reference, shown)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        From(FrameOrigin);
        ShouldNameTheOwnPage(await ReviseAsync(orderId, agreed: true));

        _provider.Requests.Count.ShouldBe(calls);
    }

    [Test]
    public async Task There_is_nothing_to_confirm_for_an_unknown_reference_or_a_draft_without_values()
    {
        var (orderId, draft) = await CreateAsync();

        foreach (var reference in new[]
                 {
                     DictorConfirmSource.ValuesPrefix + orderId,
                     DictorConfirmSource.DraftPrefix + orderId,
                     DictorConfirmSource.DraftPrefix + Guid.NewGuid(),
                     DictorConfirmSource.ValuesPrefix + Guid.NewGuid(),
                     DictorConfirmSource.DraftPrefix,
                     draft.Id(),
                     "run-" + draft.Id(),
                 })
        {
            (await _client.GetAsync(ConfirmPath + reference)).StatusCode.ShouldBe(HttpStatusCode.NotFound, reference);
        }
    }

    [Test]
    public async Task A_session_opened_with_a_recovery_code_confirms_nothing()
    {
        var (_, draft) = await CreateAsync();
        var reference = DictorConfirmSource.DraftPrefix + draft.Id();
        var shown = await ShowAsync(reference);
        await using (var context = TestDatabase.CreateContext())
        {
            await context.Database.ExecuteSqlRawAsync("UPDATE owner_session SET recovery_restricted = true");
        }

        (await ConfirmAsync(reference, shown)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        (await StateAsync(draft)).ShouldBe("AwaitingRelease");
    }

    [Test]
    public void A_consent_is_used_up_once_and_ends_after_a_short_while()
    {
        var clock = new Clock();
        var consents = new InsertedValuesConsents(clock);
        var order = Guid.NewGuid();

        consents.Give(order, "a");
        consents.TryTake(Guid.NewGuid(), "a").ShouldBeFalse();
        consents.TryTake(order, "a").ShouldBeTrue();
        consents.TryTake(order, "a").ShouldBeFalse();

        consents.Give(order, "a");
        consents.TryTake(order, "b").ShouldBeFalse();
        consents.TryTake(order, "a").ShouldBeFalse();

        consents.Give(order, "a");
        clock.Now += InsertedValuesConsents.ValidFor;
        consents.TryTake(order, "a").ShouldBeFalse();
    }

    private async Task<(string OrderId, JsonElement Draft)> CreateAsync()
    {
        var turn = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, "Brief zum Termin.", verbatim: false, templateKey: null));
        return (turn.Text("orderId"), turn.GetProperty("draft").Clone());
    }

    private async Task<JsonElement> FillAsync(JsonElement draft, string placeholder)
    {
        var response = await _client.PostAsJsonAsync(
            $"{OrderApi.DraftsPath}{draft.Id()}/placeholders",
            new { sha256 = draft.Text("sha256"), values = new Dictionary<string, string> { [placeholder] = RealName } });
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private Task<JsonElement> ShowAsync(string reference) => OrderApi.GetJsonAsync(_client, ConfirmPath + reference);

    private Task<HttpResponseMessage> ConfirmAsync(string reference, JsonElement shown) =>
        _client.PostAsJsonAsync(ConfirmPath + reference, new { tag = shown.Text("tag") });

    private Task<HttpResponseMessage> ReviseAsync(string orderId, bool agreed) =>
        _client.PostAsJsonAsync($"{OrderApi.OrdersPath}/{orderId}/messages", new { text = "Kürzer.", confirmInsertedValues = agreed });

    private async Task<string> StateAsync(JsonElement draft) =>
        (await OrderApi.GetJsonAsync(_client, OrderApi.DraftsPath + draft.Id())).Text("state");

    private static void ShouldNameTheOwnPage(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        response.Headers.GetValues(KcFreshSignIn.HeaderName).ShouldBe([KcFreshSignIn.OwnPageValue]);
    }

    private void From(string origin)
    {
        _client.DefaultRequestHeaders.Remove(HeaderNames.Origin);
        _client.DefaultRequestHeaders.Add(HeaderNames.Origin, origin);
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 26, 8, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}

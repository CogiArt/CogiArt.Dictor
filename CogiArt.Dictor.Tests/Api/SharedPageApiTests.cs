// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using CogiArt.Common.Api.Auth;
using CogiArt.Common.Api.Llm.Providers;
using CogiArt.Dictor.Api.Presentation.Hosting;
using CogiArt.Dictor.Tests.Integration;
using CogiArt.Dictor.Tests.Llm;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Net.Http.Headers;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// A page that shows several apps (<c>Dictor:Hosting:FrameOrigins</c>) writes orders, fills in placeholders, discards and saves the
/// owner's details; the release and the consent for values typed in are done on Dictor's own page: the answer names it and nothing
/// changes.
/// </summary>
[TestFixture]
public class SharedPageApiTests
{
    private const string FrameOrigin = "https://apps.example.org";
    private const string NoteWithPlaceholder = "Notiz für NAME-0001";

    private ScriptedLlmProvider _provider = null!;
    private DictorApiFactory _factory = null!;
    private HttpClient _client = null!;
    private string _ownOrigin = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _provider = new ScriptedLlmProvider(PlanAnswers.Letter);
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
        From(FrameOrigin);
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task The_release_is_done_on_the_own_page()
    {
        var draft = await OrderApi.CreateDraftAsync(_client);

        ShouldNameTheOwnPage(await OrderApi.ReleaseAsync(_client, draft.Id(), draft.Text("sha256")));

        (await OrderApi.GetJsonAsync(_client, OrderApi.DraftsPath + draft.Id())).Text("state").ShouldBe("AwaitingRelease");
        From(_ownOrigin);
        (await OrderApi.ReleaseAsync(_client, draft.Id(), draft.Text("sha256"))).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task The_consent_for_values_typed_in_is_given_on_the_own_page()
    {
        var turn = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(_client, "Brief zum Termin.", verbatim: false, templateKey: null));
        var path = $"{OrderApi.OrdersPath}/{turn.Text("orderId")}/messages";
        var calls = _provider.Requests.Count;

        ShouldNameTheOwnPage(await _client.PostAsJsonAsync(path, new { text = "Kürzer.", confirmInsertedValues = true }));
        ShouldNameTheOwnPage(await _client.PostAsync(path, new MultipartFormDataContent
        {
            { new StringContent("Kürzer."), "text" },
            { new StringContent("true"), "confirmInsertedValues" },
        }));

        _provider.Requests.Count.ShouldBe(calls);
        await OrderApi.TurnAsync(await _client.PostAsJsonAsync(path, new { text = "Kürzer." }));
        _provider.Requests.Count.ShouldBeGreaterThan(calls);
    }

    [Test]
    public async Task The_shared_page_fills_in_discards_and_saves_the_details()
    {
        var draft = await OrderApi.CreateDraftAsync(_client, NoteWithPlaceholder, "note");
        var filled = await _client.PostAsJsonAsync(
            $"{OrderApi.DraftsPath}{draft.Id()}/placeholders",
            new { sha256 = draft.Text("sha256"), values = new Dictionary<string, string> { ["NAME-0001"] = "Muster" } });

        filled.StatusCode.ShouldBe(HttpStatusCode.OK, await filled.Content.ReadAsStringAsync());
        (await _client.PostAsync($"{OrderApi.DraftsPath}{draft.Id()}/discard", null)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await _client.PutAsJsonAsync("/api/settings/profile", new { place = "Bern", language = "de" })).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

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
}

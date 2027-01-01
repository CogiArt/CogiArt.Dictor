// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CogiArt.Common.Api.AboutMe;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Tests.Api;
using CogiArt.Dictor.Tests.Integration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;

namespace CogiArt.Dictor.Tests.AboutMe;

/// <summary>
/// Filling in placeholders and a new round both make a letter again. When its sender or place came from the house and the house no
/// longer gives them, nothing is replaced and the person is told.
/// </summary>
[TestFixture]
public class PlaceholderFillWithoutHouseTests
{
    private const string LetterText = "Liebe NAME-0001, bis bald.";
    private const string Refusal = "senderUnavailable";

    private DictorApiFactory _factory = null!;
    private HttpClient _client = null!;
    private MarkerAboutMeReader _house = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _house = new MarkerAboutMeReader();
        _factory = new DictorApiFactory(services: services =>
        {
            OrderApi.Preview(new StubPreviewConverter())(services);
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
    }

    [Test]
    public async Task An_unreachable_house_keeps_the_letter_and_says_so() =>
        await RefusedAndUnchanged(new AboutMeDetails(new Dictionary<AboutMeKind, IReadOnlyList<string>>(), unreachable: true));

    [Test]
    public async Task A_house_that_gives_nothing_any_more_keeps_the_letter_and_says_so() =>
        await RefusedAndUnchanged(AboutMeDetails.Empty);

    [Test]
    public async Task A_place_from_the_house_counts_beside_an_own_sender()
    {
        await SaveProfileAsync(sender: "Own Sender", place: string.Empty);

        await RefusedAndUnchanged(AboutMeDetails.Empty);
    }

    [Test]
    public async Task Own_details_entered_meanwhile_let_the_letter_be_filled()
    {
        var draft = await OrderApi.CreateDraftAsync(_client, LetterText);
        _house.Now = AboutMeDetails.Empty;
        await SaveProfileAsync(sender: "Own Sender", place: "Own Place", signature: "Own Name");

        var response = await FillAsync(draft);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task With_the_house_still_there_the_filled_letter_keeps_the_address_and_can_be_filled_again_refused_later()
    {
        var draft = await OrderApi.CreateDraftAsync(_client, "Liebe NAME-0001 und NAME-0002");

        var first = await FillAsync(draft);
        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        var filled = await first.Content.ReadFromJsonAsync<JsonElement>();
        _house.Now = AboutMeDetails.Empty;
        var second = await FillAsync(filled, "NAME-0002");

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(second)).ShouldBe(Refusal);
    }

    [Test]
    public async Task A_new_round_without_the_house_is_refused_and_makes_no_draft_without_a_sender()
    {
        var draft = await OrderApi.CreateDraftAsync(_client, LetterText);
        var before = Directory.GetFiles(_factory.FilesRoot).Order().ToList();
        _house.Now = new AboutMeDetails(new Dictionary<AboutMeKind, IReadOnlyList<string>>(), unreachable: true);

        var response = await OrderApi.PostMessageAsync(_client, draft.Text("orderId"), "Liebe alle, bis morgen.");

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(response)).ShouldBe(Refusal);
        Directory.GetFiles(_factory.FilesRoot).Order().ToList().ShouldBe(before);
        (await OrderApi.ReleaseAsync(_client, draft.Id(), draft.Text("sha256"))).IsSuccessStatusCode.ShouldBeTrue();
    }

    [Test]
    public async Task A_new_round_after_own_details_were_entered_is_made()
    {
        var draft = await OrderApi.CreateDraftAsync(_client, LetterText);
        _house.Now = AboutMeDetails.Empty;
        await SaveProfileAsync(sender: "Own Sender", place: "Own Place", signature: "Own Name");

        var response = await OrderApi.PostMessageAsync(_client, draft.Text("orderId"), "Liebe alle, bis morgen.");

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Test]
    public async Task A_signature_that_came_from_the_house_has_to_be_entered_too()
    {
        var draft = await OrderApi.CreateDraftAsync(_client, LetterText);
        _house.Now = AboutMeDetails.Empty;
        await SaveProfileAsync(sender: "Own Sender", place: "Own Place");

        var response = await FillAsync(draft);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(response)).ShouldBe(Refusal);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task A_letter_that_never_had_a_signature_is_never_refused_for_it(bool unreachable)
    {
        await SaveProfileAsync(sender: "Own Sender", place: "Own Place");
        _house.Now = new AboutMeDetails(new Dictionary<AboutMeKind, IReadOnlyList<string>> { [AboutMeKind.FirstName] = ["Kim"] }, false);
        var draft = await OrderApi.CreateDraftAsync(_client, LetterText);
        _house.Now = new AboutMeDetails(new Dictionary<AboutMeKind, IReadOnlyList<string>>(), unreachable);

        (await FillAsync(draft)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await OrderApi.PostMessageAsync(_client, draft.Text("orderId"), "Liebe alle, bis morgen.")).StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    private async Task RefusedAndUnchanged(AboutMeDetails now)
    {
        var draft = await OrderApi.CreateDraftAsync(_client, LetterText);
        var before = Directory.GetFiles(_factory.FilesRoot).Order().ToList();
        _house.Now = now;

        var response = await FillAsync(draft);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(response)).ShouldBe(Refusal);
        Directory.GetFiles(_factory.FilesRoot).Order().ToList().ShouldBe(before);
        var release = await OrderApi.ReleaseAsync(_client, draft.Id(), draft.Text("sha256"));
        release.IsSuccessStatusCode.ShouldBeTrue();
    }

    private async Task SaveProfileAsync(string sender, string place, string signature = "") =>
        (await _client.PutAsJsonAsync("/api/settings/profile", new { sender, place, signature, language = "de" })).EnsureSuccessStatusCode();

    private Task<HttpResponseMessage> FillAsync(JsonElement draft, string placeholder = "NAME-0001") =>
        _client.PostAsJsonAsync(
            OrderApi.DraftsPath + draft.Id() + "/placeholders",
            new { sha256 = draft.Text("sha256"), values = new Dictionary<string, string> { [placeholder] = "Kim" } });
}

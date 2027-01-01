// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CogiArt.Common.Api.AboutMe;
using CogiArt.Common.Api.Llm.Providers;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Infrastructure.Llm;
using CogiArt.Dictor.Tests.Api;
using CogiArt.Dictor.Tests.Integration;
using CogiArt.Dictor.Tests.Llm;
using DocumentFormat.OpenXml.Packaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;

namespace CogiArt.Dictor.Tests.AboutMe;

/// <summary>
/// The owner's details end to end: what the model gets (first call, retry, revision), what the letter gets, and that without a
/// reachable house Dictor behaves as before. The house is a fake with invented marker values.
/// </summary>
[TestFixture]
public class AboutMeApiTests
{
    private const string Order = "Kündige meine Wohnung.";

    private static readonly AboutMeKind[] ProgramOnly =
        [AboutMeKind.Street, AboutMeKind.PostalCode, AboutMeKind.HomeTown, AboutMeKind.Country, AboutMeKind.Phone,
            AboutMeKind.FirstName, AboutMeKind.LastName];

    private DictorApiFactory? _factory;
    private ScriptedLlmProvider _provider = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _provider = new ScriptedLlmProvider(PlanAnswers.UnknownTemplate, PlanAnswers.Letter);
    }

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [Test]
    public void Dictor_asks_the_house_for_exactly_ten_kinds()
    {
        _factory = new DictorApiFactory();

        var wanted = _factory.Services.GetRequiredService<AboutMeWanted>();

        wanted.Kinds.ShouldBe(
            [
                AboutMeKind.CallName, AboutMeKind.AddressForm, AboutMeKind.Gender, AboutMeKind.Street, AboutMeKind.PostalCode,
                AboutMeKind.HomeTown, AboutMeKind.Country, AboutMeKind.Phone, AboutMeKind.FirstName, AboutMeKind.LastName,
            ],
            ignoreOrder: true);
    }

    [Test]
    public async Task No_model_request_holds_an_address_detail_and_the_letter_does()
    {
        using var client = await StartAsync(new MarkerAboutMeReader());

        var turn = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(client, Order, verbatim: false));
        var orderId = turn.Text("orderId");
        (await OrderApi.PostMessageAsync(client, orderId, "Kürzer, bitte.")).EnsureSuccessStatusCode();

        _provider.Requests.Count.ShouldBe(3);
        _provider.Requests[2].Message.ShouldContain("<previous_draft>");
        foreach (var request in _provider.Requests)
        {
            var sent = JsonSerializer.Serialize(request);
            foreach (var kind in ProgramOnly)
            {
                sent.ShouldNotContain(MarkerAboutMeReader.Marker(kind));
            }

            sent.ShouldNotContain(MarkerAboutMeReader.Marker(AboutMeKind.Occupation));
            request.SystemPrompt.ShouldContain(MarkerAboutMeReader.Marker(AboutMeKind.CallName));
            request.SystemPrompt.ShouldContain(MarkerAboutMeReader.Marker(AboutMeKind.Gender));
            request.SystemPrompt.ShouldContain(AboutMePrompt.InformalSentence);
        }

        var letter = LatestLetterText();
        foreach (var kind in ProgramOnly)
        {
            letter.ShouldContain(MarkerAboutMeReader.Marker(kind));
        }

        letter.ShouldNotContain(MarkerAboutMeReader.Marker(AboutMeKind.CallName));
        var drafts = await client.GetStringAsync($"{OrderApi.OrdersPath}/{orderId}");
        foreach (var kind in ProgramOnly)
        {
            drafts.ShouldNotContain(MarkerAboutMeReader.Marker(kind));
        }
    }

    [Test]
    public async Task A_verbatim_letter_takes_the_address_without_any_model_call()
    {
        using var client = await StartAsync(new MarkerAboutMeReader());

        await OrderApi.CreateDraftAsync(client);

        _provider.Requests.ShouldBeEmpty();
        LatestLetterText().ShouldContain(MarkerAboutMeReader.Marker(AboutMeKind.Street));
    }

    [Test]
    public async Task The_own_sender_and_place_go_first()
    {
        using var client = await StartAsync(new MarkerAboutMeReader());
        (await client.PutAsJsonAsync("/api/settings/profile", new { sender = "Own Sender Line", place = "Own Place", signature = "Own Name", language = "de" }))
            .EnsureSuccessStatusCode();

        await OrderApi.CreateDraftAsync(client);

        var letter = LatestLetterText();
        letter.ShouldContain("Own Sender Line");
        letter.ShouldContain("Own Place");
        foreach (var kind in ProgramOnly)
        {
            letter.ShouldNotContain(MarkerAboutMeReader.Marker(kind));
        }
    }

    [Test]
    public async Task An_unreachable_house_changes_neither_the_prompt_nor_the_letter()
    {
        using var client = await StartAsync(new MarkerAboutMeReader(unreachable: true));

        await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(client, Order, verbatim: false));

        _provider.Requests.ShouldAllBe(request => request.SystemPrompt == PlanPrompt.Text);
        LatestLetterText().ShouldNotContain("marker-");
    }

    [Test]
    public async Task A_new_round_of_a_model_order_is_refused_after_the_model_call_when_the_house_is_gone()
    {
        var house = new MarkerAboutMeReader();
        using var client = await StartAsync(house);
        var turn = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(client, Order, verbatim: false));
        var calls = _provider.Requests.Count;
        house.Now = new AboutMeDetails(new Dictionary<AboutMeKind, IReadOnlyList<string>>(), unreachable: true);

        var response = await OrderApi.PostMessageAsync(client, turn.Text("orderId"), "Kürzer, bitte.");

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(response)).ShouldBe("senderUnavailable");
        _provider.Requests.Count.ShouldBe(calls + 1);
    }

    [Test]
    public async Task An_empty_signature_alone_takes_the_name_of_the_house_and_a_revision_never_loses_it()
    {
        var house = new MarkerAboutMeReader();
        using var client = await StartAsync(house);
        (await client.PutAsJsonAsync("/api/settings/profile", new { sender = "Own Sender Line", place = "Own Place", signature = "", language = "de" }))
            .EnsureSuccessStatusCode();

        var turn = await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(client, Order, verbatim: false));

        LatestLetterText().ShouldContain($"{MarkerAboutMeReader.Marker(AboutMeKind.FirstName)} {MarkerAboutMeReader.Marker(AboutMeKind.LastName)}");
        house.Now = new AboutMeDetails(new Dictionary<AboutMeKind, IReadOnlyList<string>>(), unreachable: true);
        var response = await OrderApi.PostMessageAsync(client, turn.Text("orderId"), "Kürzer, bitte.");
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(response)).ShouldBe("senderUnavailable");
        _provider.Requests.ShouldAllBe(request => !request.Message.Contains("FromHouse", StringComparison.OrdinalIgnoreCase));
    }

    [Test]
    public async Task Without_a_link_to_a_house_the_prompt_is_the_plain_one()
    {
        _factory = new DictorApiFactory(services: services =>
        {
            Replace(services);
        });
        using var client = await _factory.CreateSignedInClientAsync();

        await OrderApi.TurnAsync(await OrderApi.PostOrderAsync(client, Order, verbatim: false));

        _provider.Requests.ShouldNotBeEmpty();
        _provider.Requests.ShouldAllBe(request => request.SystemPrompt == PlanPrompt.Text);
    }

    private async Task<HttpClient> StartAsync(IAboutMeReader reader)
    {
        _factory = new DictorApiFactory(services: services =>
        {
            Replace(services);
            services.RemoveAll<IAboutMeReader>();
            services.AddSingleton(reader);
        });
        return await _factory.CreateSignedInClientAsync();
    }

    private void Replace(IServiceCollection services)
    {
        services.RemoveAll<ILlmProviderFactory>();
        services.AddSingleton<ILlmProviderFactory>(new FakeLlmProviderFactory(_provider));
        services.RemoveAll<IPreviewConverter>();
        services.AddSingleton<IPreviewConverter>(new StubPreviewConverter());
    }

    private string LatestLetterText()
    {
        var path = Directory.EnumerateFiles(_factory!.FilesRoot, "*.docx", SearchOption.AllDirectories)
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .First();
        using var document = WordprocessingDocument.Open(path, false);
        return document.MainDocumentPart!.Document!.InnerText;
    }
}

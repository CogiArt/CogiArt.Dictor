// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net.Http.Json;
using System.Text.Json;
using CogiArt.Dictor.Api.Application.Mcp;
using CogiArt.Dictor.Tests.Integration;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// The lists of the web app carry a short excerpt of the text: orders the one of their latest draft, filed letters their own with
/// template and format.
/// </summary>
[TestFixture]
public class ExcerptApiTests
{
    private const string Words = "Kündigung Sehr geehrte Damen und Herren";

    private DictorApiFactory _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _factory = new DictorApiFactory(services: OrderApi.Preview(new StubPreviewConverter()));
        _client = await _factory.CreateSignedInClientAsync();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task The_order_list_shows_an_excerpt_of_the_latest_draft()
    {
        await OrderApi.CreateDraftAsync(_client);

        var orders = await OrderApi.GetJsonAsync(_client, OrderApi.OrdersPath);

        orders[0].Text("excerpt").ShouldStartWith(Words);
    }

    [Test]
    public async Task A_filed_letter_carries_template_format_and_excerpt()
    {
        var draft = await OrderApi.CreateDraftAsync(_client);
        var release = await OrderApi.ReleaseAsync(_client, draft.Id(), draft.Text("sha256"));
        var released = await release.Content.ReadFromJsonAsync<JsonElement>();

        var filings = await OrderApi.GetJsonAsync(_client, OrderApi.FilingsPath);

        foreach (var filing in new[] { released, filings[0] })
        {
            filing.Text("templateKey").ShouldBe(OrderApi.TemplateKey);
            filing.Text("format").ShouldBe("Docx");
            filing.Text("excerpt").ShouldStartWith(Words);
        }
    }
}

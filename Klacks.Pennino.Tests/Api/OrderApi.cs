// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Klacks.Pennino.Api.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// Calls of the order, draft and filing routes shared by the API tests.
/// </summary>
internal static class OrderApi
{
    internal const string OrdersPath = "/api/orders";
    internal const string DraftsPath = "/api/drafts/";
    internal const string FilingsPath = "/api/filings";
    internal const string TemplateKey = "letter-de";

    internal const string FormattedText =
        "# Kündigung\n\nSehr geehrte Damen und Herren, hiermit kündige ich **fristgerecht** per *31. März 2027*.\n\n" +
        "- erster Punkt\n- zweiter Punkt\n\n1. eins\n2. zwei\n\n| Posten | Betrag |\n|---|---|\n| Miete | 1200 |\n";

    internal static Action<IServiceCollection> Preview(IPreviewConverter converter) =>
        services =>
        {
            services.RemoveAll<IPreviewConverter>();
            services.AddSingleton(converter);
        };

    internal static Task<HttpResponseMessage> PostOrderAsync(HttpClient client, string text, bool useModel = false, string subject = "Kündigung Mietvertrag") =>
        client.PostAsJsonAsync(OrdersPath, new
        {
            templateKey = TemplateKey,
            subject,
            sender = "Hans Muster\nBahnhofstrasse 1\n8001 Zürich",
            recipient = "Vermietung AG\nSeestrasse 5\n8002 Zürich",
            place = "Zürich",
            salutation = "Sehr geehrte Damen und Herren",
            closing = "Freundliche Grüsse",
            signature = "Hans Muster",
            useModel,
            text,
        });

    internal static async Task<JsonElement> CreateDraftAsync(HttpClient client, string text = FormattedText)
    {
        var response = await PostOrderAsync(client, text);
        response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    internal static Task<HttpResponseMessage> ReleaseAsync(HttpClient client, string draftId, string sha256) =>
        client.PostAsJsonAsync(DraftsPath + draftId + "/release", new { sha256 });

    internal static async Task<JsonElement> GetJsonAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, path);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    internal static async Task<string> CodeOf(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString()!;

    internal static string Id(this JsonElement element) => element.GetProperty("id").GetString()!;

    internal static string Text(this JsonElement element, string property) => element.GetProperty(property).GetString()!;
}

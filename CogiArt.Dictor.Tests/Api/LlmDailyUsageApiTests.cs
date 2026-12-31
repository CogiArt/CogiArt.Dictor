// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CogiArt.Common.Api.Llm.Clients;
using CogiArt.Dictor.Api.Infrastructure.Time;
using CogiArt.Dictor.Tests.Integration;
using CogiArt.Dictor.Tests.Llm;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// The daily count of model calls in the real app: a writing order, planned through the library's own provider factory with a fake HTTP
/// handler, raises today's row, <c>GET api/llm/usage/today</c> answers it, and the day is the one of <c>Dictor:TimeZone</c>.
/// </summary>
[TestFixture]
public class LlmDailyUsageApiTests
{
    private const string UsagePath = "/api/llm/usage/today";
    private const string Provider = "deepseek";
    private const string ModelId = "deepseek-usage-test";

    private DictorApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    // Both zones: at every instant at least one of them is on another date than the computer that runs the test.
    [TestCase("Pacific/Kiritimati")]
    [TestCase("Etc/GMT+12")]
    public async Task A_writing_order_raises_the_count_of_the_day_in_Dictors_time_zone(string zoneName)
    {
        var handler = new RecordingHttpHandler(
            HttpStatusCode.OK,
            JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content = PlanAnswers.Letter }, finish_reason = "stop" } } }));
        _factory = new DictorApiFactory(
            settings: new Dictionary<string, string?> { [DictorTimeZone.Key] = zoneName },
            services: services =>
            {
                OrderApi.Preview(new StubPreviewConverter())(services);
                services.AddHttpClient(LlmHttpClientNames.Llm).ConfigurePrimaryHttpMessageHandler(() => handler);
            });
        using var client = await _factory.CreateSignedInClientAsync();
        await client.PutAsJsonAsync($"/api/llm/providers/{Provider}", new { apiKey = "test-key", isEnabled = true });
        await client.PostAsJsonAsync("/api/llm/models", new { modelId = ModelId, modelName = "Chat", apiModelId = "deepseek-chat", providerId = Provider });
        (await client.PutAsJsonAsync("/api/llm/tasks/writing", new { modelId = ModelId })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneName);
        var dayBefore = DayIn(zone);

        var response = await OrderApi.PostOrderAsync(client, "Schreib eine Kündigung.", verbatim: false, templateKey: null);

        response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        handler.Request.ShouldNotBeNull();
        var today = await OrderApi.GetJsonAsync(client, UsagePath);
        today.GetProperty("counted").GetBoolean().ShouldBeTrue();
        today.GetProperty("calls").GetInt64().ShouldBe(1);
        today.GetProperty("inputTokens").GetInt64().ShouldBeGreaterThan(0);
        DateOnly.Parse(today.GetProperty("day").GetString()!, System.Globalization.CultureInfo.InvariantCulture)
            .ShouldBeInRange(dayBefore, DayIn(zone));
    }

    private static DateOnly DayIn(TimeZoneInfo zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).DateTime);
}

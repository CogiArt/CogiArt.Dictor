// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Services.Assistant.Providers;
using Klacks.Pennino.Api.Infrastructure.Llm;
using Klacks.Pennino.Tests.Integration;
using Klacks.Pennino.Tests.Llm;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// The model setting and the model path of an order against the test database. No test reaches the network: the provider is a
/// fake, or the endpoint is a closed port on the own computer.
/// </summary>
[TestFixture]
public class LlmSettingsApiTests
{
    private const string SettingsPath = "/api/settings/llm";
    private const string TestPath = "/api/settings/llm/test";
    private const string PlainKey = "sk-test-key-that-must-never-come-back-4711";
    private const string ClosedLocalPort = "http://127.0.0.1:9/v1";

    private PenninoApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [Test]
    public async Task Without_a_setting_the_answer_lists_the_presets_and_is_not_configured()
    {
        using var client = await SignedInAsync();

        var settings = await OrderApi.GetJsonAsync(client, SettingsPath);

        settings.GetProperty("configured").GetBoolean().ShouldBeFalse();
        settings.GetProperty("providerKind").GetString().ShouldBe("openAiCompatible");
        settings.GetProperty("hasKey").GetBoolean().ShouldBeFalse();
        settings.GetProperty("presets").EnumerateArray().Select(preset => preset.GetProperty("key").GetString())
            .ShouldBe(["deepseek", "openai", "local"]);
        settings.GetProperty("presets")[0].GetProperty("baseUrl").GetString().ShouldBe("https://api.deepseek.com/");
        settings.GetProperty("presets")[0].GetProperty("modelName").GetString().ShouldBe("deepseek-chat");
    }

    [Test]
    public async Task A_saved_key_is_stored_encrypted_and_never_returned()
    {
        using var client = await SignedInAsync();

        var put = await client.PutAsJsonAsync(SettingsPath, new { preset = "deepseek", baseUrl = "https://api.deepseek.com", modelName = "deepseek-chat", apiKey = PlainKey });
        var putBody = await put.Content.ReadAsStringAsync();
        var getBody = await client.GetStringAsync(SettingsPath);

        put.StatusCode.ShouldBe(HttpStatusCode.OK);
        putBody.ShouldNotContain(PlainKey);
        getBody.ShouldNotContain(PlainKey);
        var settings = JsonDocument.Parse(getBody).RootElement;
        settings.GetProperty("configured").GetBoolean().ShouldBeTrue();
        settings.GetProperty("hasKey").GetBoolean().ShouldBeTrue();
        settings.GetProperty("baseUrl").GetString().ShouldBe("https://api.deepseek.com/");
        await using var context = TestDatabase.CreateContext();
        var stored = await context.LlmSettings.SingleAsync();
        stored.ProtectedApiKey.ShouldNotBeNullOrEmpty();
        stored.ProtectedApiKey.ShouldNotContain(PlainKey);
    }

    [Test]
    public async Task A_missing_key_keeps_the_stored_one_and_an_empty_key_removes_it()
    {
        using var client = await SignedInAsync();
        await client.PutAsJsonAsync(SettingsPath, new { preset = "deepseek", baseUrl = "https://api.deepseek.com", modelName = "deepseek-chat", apiKey = PlainKey });

        var kept = await (await client.PutAsJsonAsync(SettingsPath, new { preset = "deepseek", baseUrl = "https://api.deepseek.com", modelName = "deepseek-reasoner" }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var removed = await (await client.PutAsJsonAsync(SettingsPath, new { preset = "deepseek", baseUrl = "https://api.deepseek.com", modelName = "deepseek-chat", apiKey = "" }))
            .Content.ReadFromJsonAsync<JsonElement>();

        kept.GetProperty("hasKey").GetBoolean().ShouldBeTrue();
        kept.GetProperty("modelName").GetString().ShouldBe("deepseek-reasoner");
        removed.GetProperty("hasKey").GetBoolean().ShouldBeFalse();
    }

    [Test]
    public async Task A_new_host_without_a_new_key_drops_the_stored_key()
    {
        using var client = await SignedInAsync();
        await client.PutAsJsonAsync(SettingsPath, new { preset = "deepseek", baseUrl = "https://api.deepseek.com", modelName = "deepseek-chat", apiKey = PlainKey });

        var otherPath = await (await client.PutAsJsonAsync(SettingsPath, new { preset = "custom", baseUrl = "https://api.deepseek.com/v1", modelName = "deepseek-chat" }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var otherHost = await (await client.PutAsJsonAsync(SettingsPath, new { preset = "custom", baseUrl = "https://evil.example.com/v1", modelName = "deepseek-chat" }))
            .Content.ReadFromJsonAsync<JsonElement>();

        otherPath.GetProperty("hasKey").GetBoolean().ShouldBeTrue();
        otherHost.GetProperty("hasKey").GetBoolean().ShouldBeFalse();
    }

    [Test]
    public async Task The_stored_key_reaches_the_configured_endpoint_through_the_real_factory()
    {
        var handler = new RecordingHttpHandler(
            HttpStatusCode.OK,
            JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content = LetterAnswers.WellFormed }, finish_reason = "stop" } } }));
        _factory = new PenninoApiFactory(services: services =>
        {
            OrderApi.Preview(new StubPreviewConverter())(services);
            services.AddHttpClient(LlmProviderFactory.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => handler);
        });
        using var client = await _factory.CreateSignedInClientAsync();
        await client.PutAsJsonAsync(SettingsPath, new { preset = "deepseek", baseUrl = "https://api.deepseek.com", modelName = "deepseek-chat", apiKey = PlainKey });

        var response = await OrderApi.PostOrderAsync(client, "Schreib eine Kündigung.", useModel: true);
        var draft = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        draft.GetProperty("composedBy").GetString().ShouldBe("Model");
        handler.Request!.RequestUri!.ToString().ShouldBe("https://api.deepseek.com/chat/completions");
        handler.Request.Headers.Authorization!.Parameter.ShouldBe(PlainKey);
        JsonDocument.Parse(handler.Body!).RootElement.GetProperty("model").GetString().ShouldBe("deepseek-chat");
    }

    [Test]
    public void The_model_client_follows_no_redirect_uses_no_proxy_and_has_the_time_limit()
    {
        _factory = new PenninoApiFactory();
        using var scope = _factory.Services.CreateScope();

        HttpMessageHandler? handler = scope.ServiceProvider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(LlmProviderFactory.HttpClientName);
        while (handler is DelegatingHandler delegating)
        {
            handler = delegating.InnerHandler;
        }

        var sockets = handler.ShouldBeOfType<SocketsHttpHandler>();
        sockets.AllowAutoRedirect.ShouldBeFalse();
        sockets.UseProxy.ShouldBeFalse();
        scope.ServiceProvider.GetRequiredService<IHttpClientFactory>().CreateClient(LlmProviderFactory.HttpClientName).Timeout
            .ShouldBe(TimeSpan.FromSeconds(LlmComposeDefaults.HttpTimeoutSeconds));
    }

    [Test]
    public async Task A_failed_model_call_on_a_revision_stores_no_round_and_a_retry_works()
    {
        var provider = new SwitchableLlmProvider(LetterAnswers.WellFormed);
        _factory = new PenninoApiFactory(services: services =>
        {
            OrderApi.Preview(new StubPreviewConverter())(services);
            services.RemoveAll<ILlmProviderFactory>();
            services.AddSingleton<ILlmProviderFactory>(new FakeLlmProviderFactory(provider));
        });
        using var client = await _factory.CreateSignedInClientAsync();
        var first = await (await OrderApi.PostOrderAsync(client, "Erster Auftrag.", useModel: true)).Content.ReadFromJsonAsync<JsonElement>();
        var orderPath = $"{OrderApi.OrdersPath}/{first.GetProperty("orderId").GetString()}";

        provider.Failure = LlmFailureKind.Timeout;
        var failed = await client.PostAsJsonAsync($"{orderPath}/messages", new { text = "Bitte kürzer." });
        var afterFailure = await OrderApi.GetJsonAsync(client, orderPath);
        provider.Failure = null;
        var retried = await client.PostAsJsonAsync($"{orderPath}/messages", new { text = "Bitte kürzer." });

        failed.StatusCode.ShouldBe(HttpStatusCode.BadGateway);
        (await failed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("reason").GetString().ShouldBe("Timeout");
        afterFailure.GetProperty("currentRound").GetInt32().ShouldBe(1);
        afterFailure.GetProperty("messages").GetArrayLength().ShouldBe(1);
        afterFailure.GetProperty("drafts").GetArrayLength().ShouldBe(1);
        retried.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Test]
    public async Task A_local_endpoint_is_accepted_and_bad_values_are_400()
    {
        using var client = await SignedInAsync();

        var local = await client.PutAsJsonAsync(SettingsPath, new { preset = "local", baseUrl = "http://127.0.0.1:11434/v1", modelName = "llama3.1" });
        var badUrl = await client.PutAsJsonAsync(SettingsPath, new { preset = "custom", baseUrl = "ftp://example.com", modelName = "x" });
        var noModel = await client.PutAsJsonAsync(SettingsPath, new { preset = "custom", baseUrl = "https://example.com/v1", modelName = " " });
        var badPreset = await client.PutAsJsonAsync(SettingsPath, new { preset = "anthropic", baseUrl = "https://example.com/v1", modelName = "x" });

        local.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await local.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("baseUrl").GetString().ShouldBe("http://127.0.0.1:11434/v1/");
        badUrl.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await OrderApi.CodeOf(badUrl)).ShouldBe("invalidBaseUrl");
        (await OrderApi.CodeOf(noModel)).ShouldBe("invalidModelName");
        (await OrderApi.CodeOf(badPreset)).ShouldBe("unknownPreset");
    }

    [Test]
    public async Task A_deleted_setting_is_gone()
    {
        using var client = await SignedInAsync();
        await client.PutAsJsonAsync(SettingsPath, new { preset = "local", baseUrl = "http://127.0.0.1:11434/v1", modelName = "llama3.1" });

        var deleted = await client.DeleteAsync(SettingsPath);

        deleted.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await OrderApi.GetJsonAsync(client, SettingsPath)).GetProperty("configured").GetBoolean().ShouldBeFalse();
    }

    [Test]
    public async Task The_test_without_a_setting_is_409_no_model()
    {
        using var client = await SignedInAsync();

        var response = await client.PostAsync(TestPath, null);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(response)).ShouldBe("noModel");
    }

    [Test]
    public async Task The_test_against_a_closed_local_port_reports_unreachable_without_the_key()
    {
        using var client = await SignedInAsync();
        await client.PutAsJsonAsync(SettingsPath, new { preset = "local", baseUrl = ClosedLocalPort, modelName = "none", apiKey = PlainKey });

        var response = await client.PostAsync(TestPath, null);
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        body.ShouldNotContain(PlainKey);
        var result = JsonDocument.Parse(body).RootElement;
        result.GetProperty("ok").GetBoolean().ShouldBeFalse();
        result.GetProperty("error").GetString().ShouldBe(nameof(LlmFailureKind.Unreachable));
    }

    [Test]
    public async Task The_test_with_a_working_model_is_ok()
    {
        using var client = await SignedInAsync(FakeLlmProvider.Answering("ok"));

        var result = await (await client.PostAsync(TestPath, null)).Content.ReadFromJsonAsync<JsonElement>();

        result.GetProperty("ok").GetBoolean().ShouldBeTrue();
        result.GetProperty("error").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Test]
    public async Task An_order_for_the_model_gives_a_draft_written_by_the_model()
    {
        var provider = FakeLlmProvider.Answering(LetterAnswers.WellFormed);
        using var client = await SignedInAsync(provider);

        var response = await OrderApi.PostOrderAsync(client, "Schreib eine Kündigung für meine Wohnung.", useModel: true, subject: "");
        var draft = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        draft.GetProperty("composedBy").GetString().ShouldBe("Model");
        draft.GetProperty("composeWarning").GetString().ShouldBe("None");
        draft.GetProperty("subject").GetString().ShouldBe("Kündigung des Mietvertrags");
        draft.GetProperty("salutation").GetString().ShouldBe("Sehr geehrte Damen und Herren");
        draft.GetProperty("body").GetString()!.ShouldStartWith("Hiermit kündige ich");
        provider.Requests.Single().Message.ShouldContain("Schreib eine Kündigung für meine Wohnung.");
    }

    [Test]
    public async Task A_failed_model_call_is_502_with_its_kind_and_stores_nothing()
    {
        using var client = await SignedInAsync(new FakeLlmProvider(new LLMProviderResponse { Success = false, Failure = LlmFailureKind.RateLimited }));

        var response = await OrderApi.PostOrderAsync(client, "Schreib etwas.", useModel: true);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.StatusCode.ShouldBe(HttpStatusCode.BadGateway);
        body.GetProperty("code").GetString().ShouldBe("modelFailed");
        body.GetProperty("reason").GetString().ShouldBe("RateLimited");
        (await OrderApi.GetJsonAsync(client, OrderApi.OrdersPath)).GetArrayLength().ShouldBe(0);
    }

    [Test]
    public async Task An_unreadable_model_answer_gives_the_verbatim_draft_with_a_warning()
    {
        using var client = await SignedInAsync(FakeLlmProvider.Answering("I cannot help with that."));

        var draft = await (await OrderApi.PostOrderAsync(client, "Mein eigener Text.", useModel: true)).Content.ReadFromJsonAsync<JsonElement>();

        draft.GetProperty("composedBy").GetString().ShouldBe("Verbatim");
        draft.GetProperty("composeWarning").GetString().ShouldBe("ModelFormat");
        draft.GetProperty("body").GetString().ShouldBe("Mein eigener Text.");
    }

    private async Task<HttpClient> SignedInAsync(ILLMProvider? provider = null)
    {
        _factory = new PenninoApiFactory(services: services =>
        {
            OrderApi.Preview(new StubPreviewConverter())(services);
            if (provider is not null)
            {
                services.RemoveAll<ILlmProviderFactory>();
                services.AddSingleton<ILlmProviderFactory>(new FakeLlmProviderFactory(provider));
            }
        });
        return await _factory.CreateSignedInClientAsync();
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Klacks.Common.Api.Llm.Clients;
using Klacks.Common.Api.Llm.Providers;
using Klacks.Common.Api.Llm.Settings;
using Klacks.Pennino.Api.Presentation.Constants;
using Klacks.Pennino.Tests.Integration;
using Klacks.Pennino.Tests.Llm;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// The LLM area of Klacks.Common inside Pennino (<c>api/llm</c>) and the model path of an order against the test database: the routes
/// answer with the owner session, writes need the request header, keys are stored encrypted and never returned, the writing order uses
/// the model of the task <c>writing</c> through the real factory, a keyless model in the own network is allowed and a key over plain
/// http to another computer is refused. No test reaches the network: the provider is a fake, or the HTTP handler records the request.
/// </summary>
[TestFixture]
public class LlmAreaApiTests
{
    private const string ProvidersPath = "/api/llm/providers";
    private const string ModelsPath = "/api/llm/models";
    private const string TasksPath = "/api/llm/tasks";
    private const string AdministrationPath = "/api/llm/administration";
    private const string SyncLogPath = "/api/llm/models/sync-log";
    private const string PlainKey = "sk-test-key-that-must-never-come-back-4711";
    private const string DeepSeek = "deepseek";
    private const string ChatModelId = "deepseek-chat-test";
    private const string ReasonerModelId = "deepseek-reasoner-test";

    private PenninoApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [Test]
    public async Task The_library_routes_answer_with_the_owner_session_and_list_the_presets_and_both_tasks()
    {
        using var client = await SignedInAsync();

        var providers = await OrderApi.GetJsonAsync(client, ProvidersPath);
        var models = await OrderApi.GetJsonAsync(client, ModelsPath);
        var tasks = await OrderApi.GetJsonAsync(client, TasksPath);
        var administration = await OrderApi.GetJsonAsync(client, AdministrationPath);
        var log = await client.GetAsync(SyncLogPath);

        providers.EnumerateArray().Select(provider => provider.GetProperty("providerId").GetString())
            .ShouldBe(["anthropic", DeepSeek, "google", "groq", "mistral", "ollama", "openai", "qwen"], ignoreOrder: true);
        providers.EnumerateArray().ShouldAllBe(provider => !provider.GetProperty("isEnabled").GetBoolean() && !provider.GetProperty("hasApiKey").GetBoolean());
        models.GetArrayLength().ShouldBe(0);
        tasks.EnumerateArray().Select(task => (task.GetProperty("taskKey").GetString(), task.GetProperty("fallbackToDefault").GetBoolean()))
            .ShouldBe([("writing", true), ("speech-postprocess", false)]);
        administration.GetProperty("providerSettingsLocked").GetBoolean().ShouldBeFalse();
        administration.GetProperty("allowKeyOverPlainHttp").GetBoolean().ShouldBeFalse();
        log.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task A_write_without_the_request_header_is_403_and_changes_nothing()
    {
        using var client = await SignedInAsync();
        client.DefaultRequestHeaders.Remove(RequestGuardHeaders.RequiredHeaderName);

        var response = await client.PutAsJsonAsync($"{ProvidersPath}/{DeepSeek}", new { apiKey = PlainKey, isEnabled = true });

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        await using var context = TestDatabase.CreateContext();
        (await context.Set<LlmProviderSetting>().SingleAsync(provider => provider.ProviderId == DeepSeek)).IsEnabled.ShouldBeFalse();
    }

    [Test]
    public async Task A_saved_key_is_stored_encrypted_and_never_returned()
    {
        using var client = await SignedInAsync();

        var put = await client.PutAsJsonAsync($"{ProvidersPath}/{DeepSeek}", new { apiKey = PlainKey, isEnabled = true });
        var listed = await client.GetStringAsync(ProvidersPath);

        put.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        listed.ShouldNotContain(PlainKey);
        JsonDocument.Parse(listed).RootElement.EnumerateArray()
            .Single(provider => provider.GetProperty("providerId").GetString() == DeepSeek)
            .GetProperty("hasApiKey").GetBoolean().ShouldBeTrue();
        await using var context = TestDatabase.CreateContext();
        var stored = await context.Set<LlmProviderSetting>().SingleAsync(provider => provider.ProviderId == DeepSeek);
        stored.ProtectedApiKey.ShouldNotBeNullOrEmpty();
        stored.ProtectedApiKey.ShouldNotContain(PlainKey);
    }

    [Test]
    public async Task A_writing_order_uses_the_model_of_the_writing_task_with_the_stored_key_through_the_real_factory()
    {
        var handler = new RecordingHttpHandler(
            HttpStatusCode.OK,
            JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content = PlanAnswers.Letter }, finish_reason = "stop" } } }));
        _factory = new PenninoApiFactory(services: services =>
        {
            OrderApi.Preview(new StubPreviewConverter())(services);
            services.AddHttpClient(LlmHttpClientNames.Llm).ConfigurePrimaryHttpMessageHandler(() => handler);
        });
        using var client = await _factory.CreateSignedInClientAsync();
        await client.PutAsJsonAsync($"{ProvidersPath}/{DeepSeek}", new { apiKey = PlainKey, isEnabled = true });
        await client.PostAsJsonAsync(ModelsPath, new { modelId = ChatModelId, modelName = "Chat", apiModelId = "deepseek-chat", providerId = DeepSeek });
        await client.PostAsJsonAsync(ModelsPath, new { modelId = ReasonerModelId, modelName = "Reasoner", apiModelId = "deepseek-reasoner", providerId = DeepSeek });
        (await client.PutAsync($"{ModelsPath}/{ChatModelId}/default", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.PutAsJsonAsync($"{TasksPath}/writing", new { modelId = ReasonerModelId })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var response = await OrderApi.PostOrderAsync(client, "Schreib eine Kündigung.", verbatim: false, templateKey: null);
        var draft = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("draft");

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        draft.GetProperty("composedBy").GetString().ShouldBe("Model");
        handler.Request!.RequestUri!.ToString().ShouldBe("https://api.deepseek.com/v1/chat/completions");
        handler.Request.Headers.Authorization!.Parameter.ShouldBe(PlainKey);
        JsonDocument.Parse(handler.Body!).RootElement.GetProperty("model").GetString().ShouldBe("deepseek-reasoner");
    }

    [Test]
    public async Task Without_a_usable_model_a_writing_order_answers_no_model()
    {
        using var client = await SignedInAsync();

        var response = await OrderApi.PostOrderAsync(client, "Schreib eine Kündigung.", verbatim: false, templateKey: null);

        (await OrderApi.CodeOf(response)).ShouldBe("noModel");
    }

    [Test]
    public async Task A_keyless_model_in_the_own_network_is_allowed_and_a_key_over_plain_http_to_another_computer_is_refused()
    {
        using var client = await SignedInAsync();

        var keyless = await client.PutAsJsonAsync($"{ProvidersPath}/ollama", new { isEnabled = true, baseUrl = "http://192.168.1.20:11434/v1/" });
        var keyed = await client.PutAsJsonAsync($"{ProvidersPath}/ollama", new { isEnabled = true, baseUrl = "http://192.168.1.20:11434/v1/", apiKey = PlainKey, requiresApiKey = true });

        keyless.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        keyed.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await keyed.Content.ReadAsStringAsync()).ShouldNotContain(PlainKey);
    }

    [Test]
    public void The_model_client_follows_no_redirect_and_uses_no_proxy()
    {
        _factory = new PenninoApiFactory();
        using var scope = _factory.Services.CreateScope();

        HttpMessageHandler? handler = scope.ServiceProvider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(LlmHttpClientNames.Llm);
        while (handler is DelegatingHandler delegating)
        {
            handler = delegating.InnerHandler;
        }

        var sockets = handler.ShouldBeOfType<SocketsHttpHandler>();
        sockets.AllowAutoRedirect.ShouldBeFalse();
        sockets.UseProxy.ShouldBeFalse();
    }

    [Test]
    public async Task A_failed_model_call_on_a_revision_stores_no_round_and_a_retry_works()
    {
        var provider = new SwitchableLlmProvider(PlanAnswers.Letter);
        using var client = await SignedInAsync(provider);
        var first = await (await OrderApi.PostOrderAsync(client, "Erster Auftrag.", verbatim: false, templateKey: null)).Content.ReadFromJsonAsync<JsonElement>();
        var orderPath = $"{OrderApi.OrdersPath}/{first.GetProperty("orderId").GetString()}";

        provider.FailureError = "switchable: " + LlmProviderErrorTexts.RateLimitExceeded;
        var failed = await client.PostAsJsonAsync($"{orderPath}/messages", new { text = "Bitte kürzer." });
        var afterFailure = await OrderApi.GetJsonAsync(client, orderPath);
        provider.FailureError = null;
        var retried = await client.PostAsJsonAsync($"{orderPath}/messages", new { text = "Bitte kürzer." });

        failed.StatusCode.ShouldBe(HttpStatusCode.BadGateway);
        var failedBody = await failed.Content.ReadAsStringAsync();
        JsonDocument.Parse(failedBody).RootElement.GetProperty("reason").GetString().ShouldBe("RateLimited");
        failedBody.ShouldNotContain(LlmProviderErrorTexts.RateLimitExceeded);
        afterFailure.GetProperty("currentRound").GetInt32().ShouldBe(1);
        afterFailure.GetProperty("messages").GetArrayLength().ShouldBe(1);
        afterFailure.GetProperty("drafts").GetArrayLength().ShouldBe(1);
        retried.StatusCode.ShouldBe(HttpStatusCode.Created);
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

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CogiArt.Common.Api.AppLink;
using CogiArt.Common.Api.AppLink.Linked;
using CogiArt.Common.Api.Auth;
using CogiArt.Common.Api.Auth.Sessions;
using CogiArt.Common.Api.Core;
using CogiArt.Common.Api.Llm.Clients;
using CogiArt.Common.Api.Llm.Settings;
using CogiArt.Dictor.Tests.Integration;
using CogiArt.Dictor.Tests.Llm;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shouldly;

namespace CogiArt.Dictor.Tests.Api;

/// <summary>
/// Dictor as a linked app of CogiArt.Common (<c>api/app-link/source</c>): unlinked it calls nobody and behaves as before; linking takes
/// over the source's providers while model ids and task choices survive, the shared key works through the real model factory, shared
/// providers are read-only here, and no key or token reaches an answer or the log. Connecting and applying need a fresh sign-in. The source is
/// <see cref="FakeAppLinkSource"/>; no test reaches the network.
/// </summary>
[TestFixture]
public class AppLinkLinkedApiTests
{
    private const string SourcePath = "/api/app-link/source";
    private const string PreviewPath = "/api/app-link/source/preview";
    private const string ApplyPath = "/api/app-link/source/apply";
    private const string RefreshPath = "/api/app-link/source/refresh";
    private const string ProvidersPath = "/api/llm/providers";
    private const string ModelsPath = "/api/llm/models";
    private const string TasksPath = "/api/llm/tasks";
    private const string StepUpPath = "/api/session/step-up";
    private const string LocalKey = "sk-local-key-that-must-never-come-back-1192";
    private const string SharedKey = "sk-shared-key-that-must-never-come-back-5530";
    private const string DeepSeek = "deepseek";
    private const string ChatModelId = "deepseek-chat-test";
    private const string ReasonerModelId = "deepseek-reasoner-test";
    private const string UnlinkedStatus =
        """{"state":"None","sourceName":null,"sourceAddress":null,"lastCheckUtc":null,"lastSuccessUtc":null,"problem":"None","notes":null}""";

    private DictorApiFactory? _factory;
    private FakeAppLinkSource _source = null!;

    [SetUp]
    public Task SetUp()
    {
        _source = new FakeAppLinkSource();
        return TestDatabase.ResetAsync();
    }

    [TearDown]
    public void TearDown()
    {
        _factory?.Dispose();
        _source.Dispose();
    }

    [Test]
    public async Task Unlinked_the_status_is_none_as_text_and_no_call_goes_out()
    {
        using var client = await StartAsync();

        var status = await client.GetAsync(SourcePath);
        var refresh = await client.PostAsync(RefreshPath, null);

        status.StatusCode.ShouldBe(HttpStatusCode.OK);
        status.Headers.CacheControl!.NoStore.ShouldBeTrue();
        (await status.Content.ReadAsStringAsync()).ShouldBe(UnlinkedStatus);
        (await refresh.Content.ReadAsStringAsync()).ShouldBe(UnlinkedStatus);
        _factory!.Services.GetServices<IHostedService>().OfType<AppLinkScheduleService>().ShouldHaveSingleItem();
        _source.Requests.ShouldBe(0);
    }

    [Test]
    public void Dictor_gives_its_own_name_and_its_own_secret_purpose_and_is_no_source()
    {
        _factory = new DictorApiFactory();

        var options = _factory.Services.GetRequiredService<IOptions<CogiArtCommonOptions>>().Value;

        options.AppLink.LinkedEnabled.ShouldBeTrue();
        options.AppLink.SourceEnabled.ShouldBeFalse();
        options.AppLink.AppName.ShouldBe("Dictor");
        options.AppLink.SecretPurpose.ShouldBe("CogiArt.Dictor.AppLink.v1");
    }

    [Test]
    public async Task Connecting_and_applying_need_a_fresh_sign_in()
    {
        var clock = new SettableClock(DateTimeOffset.UtcNow);
        using var client = await StartAsync(collection =>
        {
            collection.RemoveAll<TimeProvider>();
            collection.AddSingleton<TimeProvider>(clock);
        });

        clock.Advance(TimeSpan.FromMinutes(OwnerSessionDefaults.FreshMinutes + 1));
        var stale = await client.PostAsJsonAsync(SourcePath, new { code = _source.Code });
        var callsAfterRefusal = _source.Requests;
        await client.PostAsJsonAsync(StepUpPath, new { password = DictorApiFactory.TestOwnerPassword });
        var fresh = await client.PostAsJsonAsync(SourcePath, new { code = _source.Code });

        stale.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        stale.Headers.GetValues(KcFreshSignIn.HeaderName).ShouldBe([KcFreshSignIn.HeaderValue]);
        callsAfterRefusal.ShouldBe(0);
        fresh.StatusCode.ShouldBe(HttpStatusCode.OK);

        clock.Advance(TimeSpan.FromMinutes(OwnerSessionDefaults.FreshMinutes + 1));
        var staleApply = await client.PostAsJsonAsync(ApplyPath, new { contentTag = FakeAppLinkSource.ContentTag });

        staleApply.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        staleApply.Headers.GetValues(KcFreshSignIn.HeaderName).ShouldBe([KcFreshSignIn.HeaderValue]);
        JsonDocument.Parse(await client.GetStringAsync(SourcePath)).RootElement.GetProperty("state").GetString().ShouldBe("Preview");
    }

    [Test]
    public async Task Linking_keeps_model_ids_and_task_choices_uses_the_shared_key_and_leaks_nothing()
    {
        var log = new TextCapturingLogger();
        var llm = new RecordingHttpHandler(
            HttpStatusCode.OK,
            JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content = PlanAnswers.Letter }, finish_reason = "stop" } } }));
        using var client = await StartAsync(services =>
        {
            OrderApi.Preview(new StubPreviewConverter())(services);
            services.AddHttpClient(LlmHttpClientNames.Llm).ConfigurePrimaryHttpMessageHandler(() => llm);
            services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(log));
            services.AddLogging(logging => logging.AddFilter<TextCapturingLogger>(null, LogLevel.Trace));
        });
        await client.PutAsJsonAsync($"{ProvidersPath}/{DeepSeek}", new { apiKey = LocalKey, isEnabled = true });
        await client.PostAsJsonAsync(ModelsPath, new { modelId = ChatModelId, modelName = "Chat", apiModelId = "deepseek-chat", providerId = DeepSeek });
        await client.PostAsJsonAsync(ModelsPath, new { modelId = ReasonerModelId, modelName = "Reasoner", apiModelId = "deepseek-reasoner", providerId = DeepSeek });
        (await client.PutAsJsonAsync($"{TasksPath}/writing", new { modelId = ReasonerModelId })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var before = await RowIdsAsync();
        var presetUrl = (await ProviderRowAsync()).BaseUrl;
        _source.Providers = [Shared(presetUrl!)];

        var connected = await client.PostAsJsonAsync(SourcePath, new { code = _source.Code });
        var connectedText = await connected.Content.ReadAsStringAsync();
        var previewText = await client.GetStringAsync(PreviewPath);
        var previewedTag = JsonDocument.Parse(previewText).RootElement.GetProperty("contentTag").GetString();
        var applied = await client.PostAsJsonAsync(ApplyPath, new { contentTag = previewedTag });
        var appliedText = await applied.Content.ReadAsStringAsync();
        var providers = await client.GetStringAsync(ProvidersPath);
        var write = await client.PutAsJsonAsync($"{ProvidersPath}/{DeepSeek}", new { apiKey = LocalKey, isEnabled = true });
        var order = await OrderApi.PostOrderAsync(client, "Schreib eine Kündigung.", verbatim: false, templateKey: null);

        connected.StatusCode.ShouldBe(HttpStatusCode.OK, connectedText);
        JsonDocument.Parse(connectedText).RootElement.GetProperty("state").GetString().ShouldBe("Preview");
        var entry = JsonDocument.Parse(previewText).RootElement.GetProperty("notes").GetProperty("providers").EnumerateArray().Single();
        entry.GetProperty("kind").GetString().ShouldBe("Replaces");
        applied.StatusCode.ShouldBe(HttpStatusCode.OK, appliedText);
        JsonDocument.Parse(appliedText).RootElement.GetProperty("state").GetString().ShouldBe("Active");
        (await RowIdsAsync()).ShouldBe(before);
        var stored = await ProviderRowAsync();
        stored.IsShared.ShouldBeTrue();
        stored.ProtectedApiKey.ShouldNotBeNull().ShouldNotContain(SharedKey);
        write.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        order.StatusCode.ShouldBe(HttpStatusCode.Created);
        llm.Request!.Headers.Authorization!.Parameter.ShouldBe(SharedKey);
        JsonDocument.Parse(llm.Body!).RootElement.GetProperty("model").GetString().ShouldBe("deepseek-reasoner");
        log.Entries.ShouldNotBeEmpty();
        var everything = string.Join('\n', new[] { connectedText, previewText, appliedText, providers }.Concat(log.Entries));
        foreach (var secret in new[] { LocalKey, SharedKey, FakeAppLinkSource.Token, _source.Code })
        {
            everything.ShouldNotContain(secret);
        }

        (await client.DeleteAsync(SourcePath)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ProviderRowAsync()).IsShared.ShouldBeFalse();
        (await client.GetStringAsync(SourcePath)).ShouldBe(UnlinkedStatus);
    }

    private static SharedAiProvider Shared(string baseUrl) => new()
    {
        ProviderId = DeepSeek,
        ProviderName = "DeepSeek",
        ApiKey = SharedKey,
        BaseUrl = baseUrl,
        RequiresApiKey = true,
        IsEnabled = true,
        Models =
        [
            new SharedAiModel { ModelId = ChatModelId, ModelName = "Chat", ApiModelId = "deepseek-chat", IsEnabled = true },
            new SharedAiModel { ModelId = ReasonerModelId, ModelName = "Reasoner", ApiModelId = "deepseek-reasoner", IsEnabled = true },
        ],
    };

    private static async Task<LlmProviderSetting> ProviderRowAsync()
    {
        await using var context = TestDatabase.CreateContext();
        return await context.Set<LlmProviderSetting>().AsNoTracking().SingleAsync(provider => provider.ProviderId == DeepSeek);
    }

    private static async Task<List<string>> RowIdsAsync()
    {
        await using var context = TestDatabase.CreateContext();
        return await context.Database.SqlQueryRaw<string>(
            "SELECT 'model:' || id::text || ':' || model_id AS \"Value\" FROM llm_model_setting " +
            "UNION ALL SELECT 'task:' || task_key || ':' || model_setting_id::text FROM llm_task_model ORDER BY 1").ToListAsync();
    }

    private async Task<HttpClient> StartAsync(Action<IServiceCollection>? services = null)
    {
        _factory = new DictorApiFactory(services: collection =>
        {
            collection.AddHttpClient(AppLinkHttpClientNames.Source).ConfigurePrimaryHttpMessageHandler(() => _source);
            services?.Invoke(collection);
        });
        return await _factory.CreateSignedInClientAsync();
    }

    private sealed class SettableClock(DateTimeOffset start) : TimeProvider
    {
        private DateTimeOffset _now = start;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;
    }
}

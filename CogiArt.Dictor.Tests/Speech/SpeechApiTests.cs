// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CogiArt.Common.Api.Speech.Settings;
using CogiArt.Common.Api.Speech.Stt;
using CogiArt.Common.Api.Llm.Providers;
using CogiArt.Dictor.Api.Infrastructure.Llm.Speech;
using CogiArt.Dictor.Api.Presentation.Constants;
using CogiArt.Dictor.Tests.Api;
using CogiArt.Dictor.Tests.Integration;
using CogiArt.Dictor.Tests.Llm;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;

namespace CogiArt.Dictor.Tests.Speech;

/// <summary>
/// The speech area of CogiArt.Common inside Dictor (<c>api/speech</c>): settings with enums as strings and the cloud models of the
/// providers stored in the LLM area, the name list, and the transcription with a stand-in Klacks.Stt and the library's
/// post-processing (merged mode, the task <c>speech-postprocess</c>) over a fake model or the real factory. Writes need the request guard header like every
/// other write.
/// </summary>
[TestFixture]
public class SpeechApiTests
{
    private const string SettingsPath = "/api/speech/settings";
    private const string StatusPath = "/api/speech/status";
    private const string InstallPath = "/api/speech/models/install";
    private const string GlossaryPath = "/api/speech/glossary";
    private const string VoicePath = "/api/speech/voice";
    private const string SynthesizePath = "/api/speech/synthesize";
    private const string TranscribePath = "/api/speech/transcribe?language=de&correct=true";
    private const string TestTranscribePath = "/api/speech/transcribe?language=de";
    private const string ProvidersPath = "/api/llm/providers";
    private const string ModelsPath = "/api/llm/models";
    private const string LocalModelId = "ollama-test";
    private const string WavMediaType = "audio/wav";
    private const string Recognised = "pinocchio schreibt eine offerte an beispiel gmbh";
    private const string Corrected = "Dictor schreibt eine Offerte an Beispiel GmbH";

    private DictorApiFactory? _factory;
    private StubLocalSttClient _stt = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _stt = new StubLocalSttClient(Recognised);
    }

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [Test]
    public async Task The_defaults_come_back_with_enums_as_strings_and_a_change_is_stored()
    {
        using var client = await Start(model: null).CreateSignedInClientAsync();

        var defaults = await client.GetFromJsonAsync<JsonElement>(SettingsPath);
        var put = await client.PutAsJsonAsync(SettingsPath, new { engine = "LocalStt", aiCorrection = false });
        var stored = await client.GetFromJsonAsync<JsonElement>(SettingsPath);

        defaults.GetProperty("engine").GetString().ShouldBe("LocalStt");
        defaults.GetProperty("aiCorrection").GetBoolean().ShouldBeTrue();
        defaults.GetProperty("postProcessMerged").GetBoolean().ShouldBeTrue();
        defaults.GetProperty("usableCloudModels").GetArrayLength().ShouldBe(0);
        put.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        stored.GetProperty("aiCorrection").GetBoolean().ShouldBeFalse();
    }

    [Test]
    public async Task An_openai_provider_with_a_key_offers_the_openai_recognition_and_deepseek_offers_none()
    {
        using var client = await Start(model: null).CreateSignedInClientAsync();

        var deepSeekSaved = await client.PutAsJsonAsync($"{ProvidersPath}/deepseek", new { apiKey = "sk-test-1", isEnabled = true });
        var deepSeek = await client.GetFromJsonAsync<JsonElement>(SettingsPath);
        var refused = await client.PutAsJsonAsync(SettingsPath, new { engine = "LocalStt", recognitionModel = "cloud-openai" });
        await client.PutAsJsonAsync($"{ProvidersPath}/openai", new { apiKey = "sk-test-2", isEnabled = true });
        var openAi = await client.GetFromJsonAsync<JsonElement>(SettingsPath);
        var unagreed = await client.PutAsJsonAsync(SettingsPath, new { engine = "LocalStt", recognitionModel = "cloud-openai" });
        var host = openAi.GetProperty("cloudModelHosts")[0].GetProperty("host").GetString();
        var chosen = await client.PutAsJsonAsync(SettingsPath, new { engine = "LocalStt", recognitionModel = "cloud-openai", recognitionHost = host });

        deepSeekSaved.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        deepSeek.GetProperty("usableCloudModels").GetArrayLength().ShouldBe(0);
        refused.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        openAi.GetProperty("usableCloudModels").EnumerateArray().Select(model => model.GetString()).ShouldBe(["cloud-openai"]);
        // Choosing a cloud model is the agreement to send recordings to its host.
        unagreed.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        chosen.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task The_name_list_is_added_changed_and_removed()
    {
        using var client = await Start(model: null).CreateSignedInClientAsync();

        var added = await client.PostAsJsonAsync(GlossaryPath, new { term = "Dictor", mishearings = new[] { "Pinocchio" } });
        var id = (await added.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
        var changed = await client.PutAsJsonAsync($"{GlossaryPath}/{id}", new { term = "Dictor", mishearings = new[] { "Pinocchio", "Penino" } });
        var listed = await client.GetFromJsonAsync<JsonElement>(GlossaryPath);
        var removed = await client.DeleteAsync($"{GlossaryPath}/{id}");
        var again = await client.DeleteAsync($"{GlossaryPath}/{id}");

        added.StatusCode.ShouldBe(HttpStatusCode.Created);
        changed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        listed.GetProperty("own")[0].GetProperty("mishearings").GetArrayLength().ShouldBe(2);
        removed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        again.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task A_dictation_comes_back_corrected_by_the_configured_model()
    {
        var model = FakeLlmProvider.Answering(Corrected);
        using var client = await Start(model).CreateSignedInClientAsync();

        var answer = await Transcribe(client, TranscribePath);
        var body = await answer.Content.ReadFromJsonAsync<JsonElement>();

        answer.StatusCode.ShouldBe(HttpStatusCode.OK);
        body.GetProperty("text").GetString().ShouldBe(Corrected);
        body.GetProperty("correction").GetString().ShouldBe("corrected");
        model.Requests.Count.ShouldBe(1);
        model.Requests[0].ModelId.ShouldBe(FakeLlmProviderFactory.ModelName);
        model.Requests[0].Message.ShouldContain(Recognised);
    }

    [Test]
    public async Task Without_a_model_the_text_comes_back_uncorrected_and_skipped()
    {
        using var client = await Start(model: null).CreateSignedInClientAsync();

        var body = await (await Transcribe(client, TranscribePath)).Content.ReadFromJsonAsync<JsonElement>();

        body.GetProperty("text").GetString().ShouldBe(Recognised);
        body.GetProperty("correction").GetString().ShouldBe("skipped");
    }

    [Test]
    public async Task A_default_model_alone_never_post_processes_a_dictation_only_a_model_chosen_for_the_speech_post_processing_does()
    {
        using var client = await Start(model: null).CreateSignedInClientAsync();
        (await client.PutAsJsonAsync($"{ProvidersPath}/ollama", new { isEnabled = true, baseUrl = "http://127.0.0.1:9/v1/" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.PostAsJsonAsync(ModelsPath, new { modelId = LocalModelId, modelName = "Test", apiModelId = "test", providerId = "ollama" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.PutAsync($"{ModelsPath}/{LocalModelId}/default", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var tasks = await client.GetFromJsonAsync<JsonElement>("/api/llm/tasks");
        var body = await (await Transcribe(client, TranscribePath)).Content.ReadFromJsonAsync<JsonElement>();

        var speechTask = tasks.EnumerateArray().Single(task => task.GetProperty("taskKey").GetString() == "speech-postprocess");
        speechTask.GetProperty("effectiveModelId").ValueKind.ShouldBe(JsonValueKind.Null);
        body.GetProperty("text").GetString().ShouldBe(Recognised);
        body.GetProperty("correction").GetString().ShouldBe("skipped");
    }

    [Test]
    public async Task A_model_that_fails_leaves_the_text_marked_uncorrected()
    {
        var model = new FakeLlmProvider(new LLMProviderResponse { Success = false });
        using var client = await Start(model).CreateSignedInClientAsync();

        var body = await (await Transcribe(client, TranscribePath)).Content.ReadFromJsonAsync<JsonElement>();

        body.GetProperty("text").GetString().ShouldBe(Recognised);
        body.GetProperty("correction").GetString().ShouldBe("uncorrected-error");
    }

    [Test]
    public async Task The_microphone_test_never_asks_the_model()
    {
        var model = FakeLlmProvider.Answering(Corrected);
        using var client = await Start(model).CreateSignedInClientAsync();

        var body = await (await Transcribe(client, TestTranscribePath)).Content.ReadFromJsonAsync<JsonElement>();

        body.GetProperty("correction").GetString().ShouldBe("skipped");
        model.Requests.ShouldBeEmpty();
    }

    [Test]
    public async Task The_status_says_ready_with_the_local_service()
    {
        using var client = await Start(model: null).CreateSignedInClientAsync();

        var status = await client.GetFromJsonAsync<JsonElement>(StatusPath);

        status.GetProperty("ready").GetBoolean().ShouldBeTrue();
        status.GetProperty("engine").GetString().ShouldBe("LocalStt");
    }

    [Test]
    public async Task A_recording_without_the_request_header_is_403_and_never_reaches_the_speech_service()
    {
        using var client = await Start(model: null).CreateSignedInClientAsync();
        client.DefaultRequestHeaders.Remove(RequestGuardHeaders.RequiredHeaderName);

        var answer = await Transcribe(client, TranscribePath);

        answer.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        _stt.Recordings.ShouldBe(0);
    }

    [Test]
    public async Task With_a_local_speech_address_configured_the_local_models_are_offered()
    {
        using var client = await Start(model: null).CreateSignedInClientAsync();

        var settings = await client.GetFromJsonAsync<JsonElement>(SettingsPath);

        settings.GetProperty("localModelsAvailable").GetBoolean().ShouldBeTrue();
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task Without_a_local_speech_address_dictor_starts_with_cloud_models_only_and_no_voice(string address)
    {
        using var client = await Start(model: null, new Dictionary<string, string?> { [DictorSpeechSettings.LocalSttUrlKey] = address })
            .CreateSignedInClientAsync();

        var settings = await client.GetFromJsonAsync<JsonElement>(SettingsPath);
        var refused = await client.PutAsJsonAsync(SettingsPath, new { engine = "LocalStt", recognitionModel = SpeechModelIds.Recognition });
        var voice = await client.GetFromJsonAsync<JsonElement>(VoicePath);
        var synthesis = await client.PostAsJsonAsync(SynthesizePath, new { text = "Guten Tag.", language = "de" });
        var status = await client.GetFromJsonAsync<JsonElement>(StatusPath);

        settings.GetProperty("localModelsAvailable").GetBoolean().ShouldBeFalse();
        refused.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        voice.GetProperty("ready").GetBoolean().ShouldBeFalse();
        voice.GetProperty("reason").GetString().ShouldBe("NoLocalService");
        voice.GetProperty("spokenReplies").GetBoolean().ShouldBeFalse();
        synthesis.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        status.GetProperty("reason").GetString().ShouldBe("NoLocalService");
        _stt.Recordings.ShouldBe(0);
    }

    [Test]
    public async Task A_service_with_no_model_gets_only_what_the_owner_asks_for()
    {
        _stt.Models = [];
        using var client = await Start(model: null).CreateSignedInClientAsync();

        var missing = (await client.GetFromJsonAsync<JsonElement>(StatusPath)).GetProperty("missingModels");

        missing.EnumerateArray().Select(model => model.GetProperty("id").GetString())
            .ShouldBe([SpeechModelIds.Recognition, SpeechModelIds.Voice]);
        _stt.Installs.ShouldBeEmpty();

        var asked = await client.PostAsJsonAsync(InstallPath, new { modelIds = new[] { SpeechModelIds.Voice } });

        asked.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        for (var attempt = 0; attempt < 100 && _stt.Installs.Count == 0; attempt++)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }

        await Task.Delay(TimeSpan.FromSeconds(1));
        _stt.Installs.ShouldBe([SpeechModelIds.Voice]);
    }

    private DictorApiFactory Start(FakeLlmProvider? model, IReadOnlyDictionary<string, string?>? settings = null)
    {
        _factory = new DictorApiFactory(settings: settings, services: collection =>
        {
            collection.RemoveAll<ILocalSttClient>();
            collection.RemoveAll<ILocalSpeechModelsClient>();
            collection.AddSingleton<ILocalSttClient>(_stt);
            collection.AddSingleton<ILocalSpeechModelsClient>(_stt);
            if (model is not null)
            {
                collection.RemoveAll<ILlmProviderFactory>();
                collection.AddScoped<ILlmProviderFactory>(_ => new FakeLlmProviderFactory(model));
            }
        });
        return _factory;
    }

    private static Task<HttpResponseMessage> Transcribe(HttpClient client, string path)
    {
        var content = new ByteArrayContent(TestWav.Silence());
        content.Headers.ContentType = new MediaTypeHeaderValue(WavMediaType);
        return client.PostAsync(path, content);
    }
}

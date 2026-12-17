// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Text.Json;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models.Assistant;
using Klacks.Pennino.Api.Domain.Services.Assistant.Providers;
using Klacks.Pennino.Api.Infrastructure.Llm;
using Klacks.Pennino.Api.Infrastructure.Llm.Providers.Generic;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Klacks.Pennino.Tests.Llm;

[TestFixture]
public class GenericOpenAICompatibleProviderTests
{
    private const string Answer =
        """{"choices":[{"message":{"role":"assistant","content":"Hallo"},"finish_reason":"stop"}],"usage":{"prompt_tokens":12,"completion_tokens":3}}""";

    [TestCase("https://api.deepseek.com", "https://api.deepseek.com/chat/completions")]
    [TestCase("https://api.deepseek.com/", "https://api.deepseek.com/chat/completions")]
    [TestCase("http://127.0.0.1:11434/v1", "http://127.0.0.1:11434/v1/chat/completions")]
    [TestCase("http://192.168.1.20:1234/v1/", "http://192.168.1.20:1234/v1/chat/completions")]
    public async Task The_call_goes_to_chat_completions_below_the_base_url(string baseUrl, string expected)
    {
        var handler = new RecordingHttpHandler(HttpStatusCode.OK, Answer);

        var response = await Provider(handler, baseUrl, "key-123").ProcessAsync(Request());

        response.Success.ShouldBeTrue();
        response.Content.ShouldBe("Hallo");
        response.Usage.InputTokens.ShouldBe(12);
        handler.Request!.RequestUri!.ToString().ShouldBe(expected);
        handler.Request.Method.ShouldBe(HttpMethod.Post);
    }

    [Test]
    public async Task The_body_has_model_system_and_user_message_and_the_key_is_a_bearer_header()
    {
        var handler = new RecordingHttpHandler(HttpStatusCode.OK, Answer);

        await Provider(handler, "https://api.deepseek.com", "key-123").ProcessAsync(Request());

        var body = JsonDocument.Parse(handler.Body!).RootElement;
        body.GetProperty("model").GetString().ShouldBe("deepseek-chat");
        body.GetProperty("max_tokens").GetInt32().ShouldBe(500);
        body.GetProperty("messages")[0].GetProperty("role").GetString().ShouldBe("system");
        body.GetProperty("messages")[1].GetProperty("content").GetString().ShouldBe("Brief bitte");
        body.TryGetProperty("tools", out _).ShouldBeFalse();
        handler.Request!.Headers.Authorization!.Scheme.ShouldBe("Bearer");
        handler.Request.Headers.Authorization.Parameter.ShouldBe("key-123");
    }

    [Test]
    public async Task Without_a_key_no_authorization_header_is_sent()
    {
        var handler = new RecordingHttpHandler(HttpStatusCode.OK, Answer);

        await Provider(handler, "http://127.0.0.1:11434/v1", null).ProcessAsync(Request());

        handler.Request!.Headers.Authorization.ShouldBeNull();
    }

    [TestCase(HttpStatusCode.Unauthorized, LlmFailureKind.Unauthorized)]
    [TestCase(HttpStatusCode.PaymentRequired, LlmFailureKind.Unauthorized)]
    [TestCase(HttpStatusCode.NotFound, LlmFailureKind.NotFound)]
    [TestCase(HttpStatusCode.TooManyRequests, LlmFailureKind.RateLimited)]
    [TestCase(HttpStatusCode.InternalServerError, LlmFailureKind.ProviderError)]
    public async Task An_error_status_gives_its_fixed_kind_and_never_the_provider_text(HttpStatusCode status, LlmFailureKind expected)
    {
        var handler = new RecordingHttpHandler(status, """{"error":{"message":"secret request echo"}}""");

        var response = await Provider(handler, "https://api.deepseek.com", "key").ProcessAsync(Request());

        response.Success.ShouldBeFalse();
        response.Failure.ShouldBe(expected);
        response.Content.ShouldBeEmpty();
    }

    [Test]
    public async Task An_unreachable_endpoint_and_a_timeout_give_their_kinds()
    {
        var unreachable = new RecordingHttpHandler(HttpStatusCode.OK, Answer, new HttpRequestException("refused"));
        var slow = new RecordingHttpHandler(HttpStatusCode.OK, Answer, new TaskCanceledException("timeout"));

        (await Provider(unreachable, "http://127.0.0.1:9/v1", null).ProcessAsync(Request())).Failure.ShouldBe(LlmFailureKind.Unreachable);
        (await Provider(slow, "http://127.0.0.1:9/v1", null).ProcessAsync(Request())).Failure.ShouldBe(LlmFailureKind.Timeout);
    }

    [Test]
    public async Task Reasoning_is_never_the_answer_and_a_length_stop_is_reported()
    {
        var handler = new RecordingHttpHandler(
            HttpStatusCode.OK,
            """{"choices":[{"message":{"role":"assistant","content":"","reasoning_content":"thinking..."},"finish_reason":"length"}]}""");

        var response = await Provider(handler, "https://api.deepseek.com", "key").ProcessAsync(Request());

        response.Success.ShouldBeTrue();
        response.Content.ShouldBeEmpty();
        response.ReasoningWithoutContent.ShouldBeTrue();
        response.OutputTruncated.ShouldBeTrue();
    }

    [Test]
    public async Task A_cancellation_by_the_caller_is_thrown()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var handler = new RecordingHttpHandler(HttpStatusCode.OK, Answer, new TaskCanceledException());

        await Should.ThrowAsync<OperationCanceledException>(
            () => Provider(handler, "https://api.deepseek.com", "key").ProcessAsync(Request(), cancelled.Token));
    }

    [Test]
    public void The_named_model_client_reads_at_most_two_megabytes_of_an_answer()
    {
        var services = new ServiceCollection().AddPenninoLlm().BuildServiceProvider();

        var client = services.GetRequiredService<IHttpClientFactory>().CreateClient(LlmProviderFactory.HttpClientName);

        client.MaxResponseContentBufferSize.ShouldBe(LlmPlanDefaults.MaxResponseBytes);
        LlmPlanDefaults.MaxResponseBytes.ShouldBe(2 * 1024 * 1024);
    }

    [Test]
    public async Task An_answer_over_the_response_limit_is_a_provider_error()
    {
        var oversized = Answer.Replace("Hallo", new string('x', LlmPlanDefaults.MaxResponseBytes));
        var handler = new RecordingHttpHandler(HttpStatusCode.OK, oversized);
        var client = new HttpClient(handler) { MaxResponseContentBufferSize = LlmPlanDefaults.MaxResponseBytes };

        var response = await Provider(client, "https://api.deepseek.com", "key-123").ProcessAsync(Request());

        response.Success.ShouldBeFalse();
        response.Failure.ShouldBe(LlmFailureKind.ProviderError);
    }

    private static GenericOpenAICompatibleProvider Provider(RecordingHttpHandler handler, string baseUrl, string? key) =>
        Provider(new HttpClient(handler), baseUrl, key);

    private static GenericOpenAICompatibleProvider Provider(HttpClient client, string baseUrl, string? key)
    {
        var provider = new GenericOpenAICompatibleProvider(client, NullLogger<GenericOpenAICompatibleProvider>.Instance);
        provider.Configure(new LLMProvider
        {
            ProviderId = "test",
            ProviderName = "test",
            ApiKey = key,
            BaseUrl = baseUrl,
            IsEnabled = true,
            RequiresApiKey = false,
        });
        return provider;
    }

    private static LLMProviderRequest Request() =>
        new() { ModelId = "deepseek-chat", SystemPrompt = "System", Message = "Brief bitte", MaxTokens = 500 };
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using CogiArt.Common.Api.Core;
using CogiArt.Common.Api.Llm.Clients;
using CogiArt.Common.Api.Llm.Clients.Anthropic;
using CogiArt.Common.Api.Llm.Clients.Gemini;
using CogiArt.Common.Api.Llm.Providers;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Domain.Exceptions;
using CogiArt.Dictor.Api.Infrastructure.Llm;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shouldly;

namespace CogiArt.Dictor.Tests.Llm;

/// <summary>
/// A model that refuses the output-token limit of the planning call with an unclassified 400 gets exactly one more call with the lower
/// limit, which is then kept per model for later rounds; classified errors are not retried, a second refusal fails the round, and the
/// retry of an invalid answer still follows. The real library clients report a refused limit with a text the planner recognises.
/// </summary>
[TestFixture]
public class OutputTokenCapTests
{
    private const string RejectedError = "limited API error for model fake-model: " + LlmProviderErrorTexts.Rejected;
    private const string LimitBody = """{"error":{"message":"max_tokens is too large: 8000. This model supports at most 4096 tokens."}}""";
    private const string KeyBody = """{"error":{"message":"invalid x-api-key"}}""";
    private const string ModelId = "model-x";

    [Test]
    public async Task A_refused_limit_is_retried_once_with_the_lower_limit_and_kept_for_the_next_round()
    {
        var provider = new OutputLimitLlmProvider(LlmPlanDefaults.FallbackMaxTokens, RejectedError, PlanAnswers.Letter);
        var caps = new OutputTokenCaps();
        var planner = Planner(provider, caps);

        var plan = await planner.PlanAsync(Request(), CancellationToken.None);
        await planner.PlanAsync(Request(), CancellationToken.None);

        plan.Draft!.TemplateKey.ShouldBe("letter");
        provider.Requests.Select(request => request.MaxTokens)
            .ShouldBe([LlmPlanDefaults.MaxTokens, LlmPlanDefaults.FallbackMaxTokens, LlmPlanDefaults.FallbackMaxTokens]);
        caps.For(provider.ProviderId, FakeLlmProviderFactory.ModelName).ShouldBe(LlmPlanDefaults.FallbackMaxTokens);
    }

    [Test]
    public async Task Another_model_keeps_the_full_limit()
    {
        var caps = new OutputTokenCaps();
        await Planner(new OutputLimitLlmProvider(LlmPlanDefaults.FallbackMaxTokens, RejectedError, PlanAnswers.Letter), caps)
            .PlanAsync(Request(), CancellationToken.None);
        var other = new OutputLimitLlmProvider(LlmPlanDefaults.MaxTokens, RejectedError, PlanAnswers.Letter);

        await new LlmOrderPlanner(new FakeLlmProviderFactory(other, "other-model"), caps, NullLogger<LlmOrderPlanner>.Instance)
            .PlanAsync(Request(), CancellationToken.None);

        other.Requests.Single().MaxTokens.ShouldBe(LlmPlanDefaults.MaxTokens);
        caps.For(other.ProviderId, "other-model").ShouldBe(LlmPlanDefaults.MaxTokens);
    }

    [Test]
    public async Task A_classified_error_is_not_retried_with_the_lower_limit()
    {
        var provider = new OutputLimitLlmProvider(0, "limited: " + LlmProviderErrorTexts.ContextTooLong, PlanAnswers.Letter);

        var failure = await Should.ThrowAsync<ModelCallFailedException>(
            () => Planner(provider, new OutputTokenCaps()).PlanAsync(Request(), CancellationToken.None));

        failure.Kind.ShouldBe(LlmFailureKind.ProviderError);
        provider.Requests.Count.ShouldBe(1);
    }

    [Test]
    public async Task A_second_refusal_fails_the_round_after_two_calls_and_learns_nothing()
    {
        var provider = new OutputLimitLlmProvider(LlmPlanDefaults.FallbackMaxTokens - 1, RejectedError, PlanAnswers.Letter);
        var caps = new OutputTokenCaps();

        var failure = await Should.ThrowAsync<ModelCallFailedException>(
            () => Planner(provider, caps).PlanAsync(Request(), CancellationToken.None));

        failure.Kind.ShouldBe(LlmFailureKind.ProviderError);
        provider.Requests.Select(request => request.MaxTokens).ShouldBe([LlmPlanDefaults.MaxTokens, LlmPlanDefaults.FallbackMaxTokens]);
        caps.For(provider.ProviderId, FakeLlmProviderFactory.ModelName).ShouldBe(LlmPlanDefaults.MaxTokens);
    }

    [Test]
    public async Task The_limit_retry_does_not_use_up_the_retry_of_an_invalid_answer()
    {
        var provider = new OutputLimitLlmProvider(
            LlmPlanDefaults.FallbackMaxTokens, RejectedError, PlanAnswers.UnknownTemplate, PlanAnswers.Letter);

        var plan = await Planner(provider, new OutputTokenCaps()).PlanAsync(Request(), CancellationToken.None);

        plan.Draft!.TemplateKey.ShouldBe("letter");
        provider.Requests.Select(request => request.MaxTokens)
            .ShouldBe([LlmPlanDefaults.MaxTokens, LlmPlanDefaults.FallbackMaxTokens, LlmPlanDefaults.FallbackMaxTokens]);
        provider.Requests[2].Message.ShouldContain("<refused_answer>");
    }

    private static IEnumerable<TestCaseData> RealClients()
    {
        yield return new TestCaseData(typeof(DeepSeekLlmProviderClient), "deepseek", "https://llm.test/v1/").SetArgDisplayNames("DeepSeek");
        yield return new TestCaseData(typeof(OpenAiLlmProviderClient), "openai", "https://llm.test/v1/").SetArgDisplayNames("OpenAI");
        yield return new TestCaseData(typeof(MistralLlmProviderClient), "mistral", "https://llm.test/v1/").SetArgDisplayNames("Mistral");
        yield return new TestCaseData(typeof(GenericOpenAiCompatibleLlmProviderClient), "ollama", "https://llm.test/v1/").SetArgDisplayNames("Generic");
        yield return new TestCaseData(typeof(AnthropicLlmProviderClient), "anthropic", "https://llm.test/v1/").SetArgDisplayNames("Anthropic");
        yield return new TestCaseData(typeof(GeminiLlmProviderClient), "google", "https://llm.test/v1beta/").SetArgDisplayNames("Gemini");
    }

    [TestCaseSource(nameof(RealClients))]
    public async Task A_400_about_the_limit_from_a_real_client_is_recognised_without_the_providers_words(
        Type clientType, string providerId, string baseUrl)
    {
        var response = await RealCall(clientType, providerId, baseUrl, HttpStatusCode.BadRequest, LimitBody);

        response.Success.ShouldBeFalse();
        OutputLimitRejection.Matches(response.Error).ShouldBeTrue(response.Error);
        response.Error!.ShouldNotContain("at most 4096");
    }

    [TestCaseSource(nameof(RealClients))]
    public async Task A_refused_key_from_a_real_client_is_not_taken_for_a_limit(Type clientType, string providerId, string baseUrl)
    {
        var response = await RealCall(clientType, providerId, baseUrl, HttpStatusCode.Unauthorized, KeyBody);

        response.Success.ShouldBeFalse();
        OutputLimitRejection.Matches(response.Error).ShouldBeFalse(response.Error);
    }

    private static async Task<LLMProviderResponse> RealCall(Type clientType, string providerId, string baseUrl, HttpStatusCode status, string body)
    {
        using var http = new HttpClient(new RecordingHttpHandler(status, body));
        var logger = typeof(NullLogger<>).MakeGenericType(clientType).GetField(nameof(NullLogger<object>.Instance))!.GetValue(null);
        var provider = (ILLMProvider)Activator.CreateInstance(clientType, http, logger, Options.Create(new CogiArtCommonOptions()))!;
        provider.Configure(new LLMProvider
        {
            ProviderId = providerId, ProviderName = providerId, BaseUrl = baseUrl, ApiKey = "configured-key",
            ApiVersion = "2023-06-01", RequiresApiKey = true, IsEnabled = true,
        });

        return await provider.ProcessAsync(new LLMProviderRequest { ModelId = ModelId, Message = "hello", MaxTokens = LlmPlanDefaults.MaxTokens });
    }

    private static LlmOrderPlanner Planner(ILLMProvider provider, IOutputTokenCaps caps) =>
        new(new FakeLlmProviderFactory(provider), caps, NullLogger<LlmOrderPlanner>.Instance);

    private static PlanningRequest Request() =>
        new(Guid.NewGuid(), [new ConversationEntry(MessageAuthor.Owner, "Kündige meine Wohnung.")], null, null, "de", "CH", new DateOnly(2026, 12, 18), []);
}

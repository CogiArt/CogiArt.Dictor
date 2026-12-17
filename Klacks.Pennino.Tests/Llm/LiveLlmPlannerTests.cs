// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Models;
using Klacks.Pennino.Api.Domain.Models.Assistant;
using Klacks.Pennino.Api.Infrastructure.Llm;
using Klacks.Pennino.Api.Infrastructure.Llm.Providers.Generic;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Klacks.Pennino.Tests.Llm;

/// <summary>
/// One real planning call against DeepSeek. Explicit and opt-in: runs only with <c>PENNINO_TEST_LLM_KEY</c> set.
/// </summary>
[TestFixture]
[Explicit("Calls a real model; needs PENNINO_TEST_LLM_KEY.")]
[Category("LiveLlm")]
public class LiveLlmPlannerTests
{
    private const string KeyVariable = "PENNINO_TEST_LLM_KEY";
    private const string BaseUrl = "https://api.deepseek.com/";
    private const string Model = "deepseek-chat";

    [Test]
    public async Task An_offer_order_gives_an_offer_plan()
    {
        var key = Environment.GetEnvironmentVariable(KeyVariable);
        if (string.IsNullOrWhiteSpace(key))
        {
            Assert.Ignore($"{KeyVariable} is not set.");
        }

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(LlmPlanDefaults.HttpTimeoutSeconds) };
        var provider = new GenericOpenAICompatibleProvider(http, NullLogger<GenericOpenAICompatibleProvider>.Instance);
        provider.Configure(new LLMProvider { BaseUrl = BaseUrl, ApiKey = key });
        var planner = new LlmOrderPlanner(new FakeLlmProviderFactory(provider), NullLogger<LlmOrderPlanner>.Instance);

        var plan = await planner.PlanAsync(
            new PlanningRequest(
                [new ConversationEntry(MessageAuthor.Owner, "Offerte an Beispiel AG, Frau Muster: drei Beratungstage à CHF 1200.")],
                null,
                null,
                "de",
                DateOnly.FromDateTime(DateTime.Today),
                []),
            CancellationToken.None);

        plan.Draft!.TemplateKey.ShouldBe("offer");
        plan.Draft.Fields.Total.ShouldBe(3600m);
    }
}

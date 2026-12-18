// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Common.Api.Core;
using Klacks.Common.Api.Llm.Clients;
using Klacks.Common.Api.Llm.Providers;
using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Infrastructure.Llm;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Klacks.Pennino.Tests.Llm;

/// <summary>
/// One real planning call against DeepSeek through the DeepSeek client of Klacks.Common. Explicit and opt-in: runs only with
/// <c>PENNINO_TEST_LLM_KEY</c> set.
/// </summary>
[TestFixture]
[Explicit("Calls a real model; needs PENNINO_TEST_LLM_KEY.")]
[Category("LiveLlm")]
public class LiveLlmPlannerTests
{
    private const string KeyVariable = "PENNINO_TEST_LLM_KEY";
    private const string BaseUrl = "https://api.deepseek.com/";
    private const string Model = "deepseek-chat";
    private const string ProviderId = "deepseek";

    [Test]
    public async Task An_offer_order_gives_an_offer_plan()
    {
        var key = Environment.GetEnvironmentVariable(KeyVariable);
        if (string.IsNullOrWhiteSpace(key))
        {
            Assert.Ignore($"{KeyVariable} is not set.");
        }

        using var http = new HttpClient();
        var provider = new DeepSeekLlmProviderClient(http, NullLogger<DeepSeekLlmProviderClient>.Instance, Options.Create(new KlacksCommonOptions()));
        provider.Configure(new LLMProvider { ProviderId = ProviderId, ProviderName = ProviderId, BaseUrl = BaseUrl, ApiKey = key, IsEnabled = true, RequiresApiKey = true });
        var planner = new LlmOrderPlanner(new FakeLlmProviderFactory(provider, Model), new OutputTokenCaps(), NullLogger<LlmOrderPlanner>.Instance);

        var plan = await planner.PlanAsync(
            new PlanningRequest(
                Guid.NewGuid(),
                [new ConversationEntry(MessageAuthor.Owner, "Offerte an Beispiel AG, Frau Muster: drei Beratungstage à CHF 1200.")],
                null,
                null,
                "de",
                "CH",
                DateOnly.FromDateTime(DateTime.Today),
                []),
            CancellationToken.None);

        plan.Draft!.TemplateKey.ShouldBe("offer");
        plan.Draft.Fields.Total.ShouldBe(3600m);
    }
}

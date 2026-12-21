// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Core;
using CogiArt.Common.Api.Llm.Clients;
using CogiArt.Common.Api.Llm.Providers;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Infrastructure.Llm;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shouldly;

namespace CogiArt.Dictor.Tests.Llm;

/// <summary>
/// One real planning call against DeepSeek through the DeepSeek client of CogiArt.Common. Explicit and opt-in: runs only with
/// <c>DICTOR_TEST_LLM_KEY</c> set.
/// </summary>
[TestFixture]
[Explicit("Calls a real model; needs DICTOR_TEST_LLM_KEY.")]
[Category("LiveLlm")]
public class LiveLlmPlannerTests
{
    private const string KeyVariable = "DICTOR_TEST_LLM_KEY";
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
        var provider = new DeepSeekLlmProviderClient(http, NullLogger<DeepSeekLlmProviderClient>.Instance, Options.Create(new CogiArtCommonOptions()));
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

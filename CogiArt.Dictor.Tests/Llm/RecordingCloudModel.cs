// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CogiArt.Common.Api.Llm.Clients;
using CogiArt.Common.Api.Llm.Settings;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace CogiArt.Dictor.Tests.Llm;

/// <summary>
/// Stands in front of the network: the library's real factory and client run, no request leaves, and the texts of each request are
/// kept as the model would read them. Each step answers one request.
/// </summary>
internal sealed class RecordingCloudModel : HttpMessageHandler
{
    private const string ModelId = "recorded-model";

    internal ConcurrentQueue<string> Sent { get; } = new();

    internal ConcurrentQueue<string> Steps { get; } = new();

    internal string AllSent => string.Join('\n', Sent);

    internal void Register(IServiceCollection services) =>
        services.AddHttpClient(LlmHttpClientNames.Llm).ConfigurePrimaryHttpMessageHandler(() => this);

    /// <param name="client">A signed-in client</param>
    /// <param name="providerId">The provider; the local one needs no key</param>
    internal static async Task ChooseAsync(HttpClient client, string providerId = LlmProviderIds.OpenAi)
    {
        object provider = providerId == LlmProviderIds.OpenAi ? new { apiKey = "test-key", isEnabled = true } : new { isEnabled = true };
        await OkAsync(client.PutAsJsonAsync($"/api/llm/providers/{providerId}", provider));
        await OkAsync(client.PostAsJsonAsync("/api/llm/models", new { modelId = ModelId, modelName = ModelId, apiModelId = ModelId, providerId }));
        await OkAsync(client.PutAsJsonAsync($"/api/llm/models/{ModelId}/enabled", new { isEnabled = true }));
        await OkAsync(client.PutAsJsonAsync("/api/llm/tasks/writing", new { modelId = ModelId }));
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
        Sent.Enqueue(string.Join('\n', body.RootElement.GetProperty("messages").EnumerateArray().Select(message => message.GetProperty("content").GetString())));
        Steps.TryDequeue(out var content).ShouldBeTrue("The model was asked more often than the test has answers.");
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            RequestMessage = request,
            Content = JsonContent.Create(new
            {
                choices = new[] { new { index = 0, message = new { role = "assistant", content }, finish_reason = "stop" } },
                usage = new { prompt_tokens = 7, completion_tokens = 2, total_tokens = 9 },
            }),
        };
    }

    private static async Task OkAsync(Task<HttpResponseMessage> sending)
    {
        var response = await sending;
        response.IsSuccessStatusCode.ShouldBeTrue($"{response.RequestMessage!.RequestUri}: {response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }
}

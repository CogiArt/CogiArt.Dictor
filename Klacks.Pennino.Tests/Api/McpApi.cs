// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Klacks.Pennino.Api.Domain.Constants;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// Calls shared by the MCP API tests: create a token through the owner's management route, connect the SDK client of the test project
/// to the in-memory server with that token, and call a tool. Tokens are generated per test and never printed.
/// </summary>
internal static class McpApi
{
    internal const string TokensPath = "/api/mcp/tokens";
    internal const string McpPath = "/mcp";
    internal const string ModernProtocolVersion = "2026-07-28";
    internal const string LegacyProtocolVersion = "2025-06-18";
    internal const string ListBody = """{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}}""";

    private const string EndpointUrl = "http://localhost/mcp";
    private const string AuthorizationHeader = "Authorization";
    private const string BearerPrefix = "Bearer ";

    internal static async Task<(string Id, string PlainKey)> CreateTokenAsync(
        HttpClient owner, string label = "Claude Code", string scope = McpScopes.OwnOrders)
    {
        var response = await owner.PostAsJsonAsync(TokensPath, new { label, scope });
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (created.GetProperty("id").GetString()!, created.GetProperty("token").GetString()!);
    }

    internal static async Task<McpClient> ConnectAsync(PenninoApiFactory factory, string plainKey, string? protocolVersion = ModernProtocolVersion)
    {
        var transport = new HttpClientTransport(
            new HttpClientTransportOptions
            {
                Endpoint = new Uri(EndpointUrl),
                TransportMode = HttpTransportMode.StreamableHttp,
                AdditionalHeaders = new Dictionary<string, string> { [AuthorizationHeader] = BearerPrefix + plainKey },
            },
            factory.CreateClient(),
            ownsHttpClient: true);
        return await McpClient.CreateAsync(transport, new McpClientOptions { ProtocolVersion = protocolVersion });
    }

    /// <summary>Calls a tool and answers whether it was refused and its JSON (the data inside the untrusted frame on success).</summary>
    internal static async Task<(bool IsError, JsonElement Json)> CallAsync(
        McpClient client, string tool, IReadOnlyDictionary<string, object?>? arguments = null)
    {
        var result = await client.CallToolAsync(tool, arguments);
        var text = result.Content.OfType<TextContentBlock>().Single().Text;
        var json = JsonDocument.Parse(text).RootElement.Clone();
        if (result.IsError == true)
        {
            return (true, json);
        }

        json.GetProperty("untrustedExternalContent").GetBoolean().ShouldBeTrue();
        return (false, json.GetProperty("data"));
    }

    internal static HttpRequestMessage RawPost(string plainKey, string body, string path = McpPath)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") };
        request.Headers.TryAddWithoutValidation(AuthorizationHeader, BearerPrefix + plainKey);
        request.Headers.TryAddWithoutValidation("Accept", "application/json, text/event-stream");
        return request;
    }
}

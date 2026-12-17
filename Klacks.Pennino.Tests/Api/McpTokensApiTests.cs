// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Tests.Integration;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// The owner's management routes of the MCP tokens: a created token is in the answer once and never in the list, only its hash is
/// stored, the list shows suffix, visibility, state and last use, a label is checked, ten active tokens are the limit, revoking is
/// idempotent and unknown ids are 404, and every route needs the session and (for writes) the request header.
/// </summary>
[TestFixture]
public class McpTokensApiTests
{
    private const string ListBody = """{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}}""";

    private PenninoApiFactory? _factory;

    [SetUp]
    public Task SetUp() => TestDatabase.ResetAsync();

    [TearDown]
    public void TearDown() => _factory?.Dispose();

    [Test]
    public async Task A_created_token_is_shown_once_and_the_list_never_carries_it()
    {
        using var owner = await StartAsync();

        var response = await owner.PostAsJsonAsync(McpApi.TokensPath, new { label = "  Claude Code  " });
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        var key = created.GetProperty("plainKey").GetString()!;
        var listText = await owner.GetStringAsync(McpApi.TokensPath);
        var entry = JsonDocument.Parse(listText).RootElement.EnumerateArray().Single();

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        key.ShouldStartWith(McpDefaults.TokenPrefix);
        created.GetProperty("label").GetString().ShouldBe("Claude Code");
        created.GetProperty("visibility").GetString().ShouldBe("OwnOrders");
        created.GetProperty("displaySuffix").GetString().ShouldBe(key[^4..]);
        listText.ShouldNotContain(key);
        listText.ShouldNotContain(key[McpDefaults.TokenPrefix.Length..]);
        entry.TryGetProperty("plainKey", out _).ShouldBeFalse();
        entry.TryGetProperty("tokenHash", out _).ShouldBeFalse();
        entry.GetProperty("state").GetString().ShouldBe("Active");
        entry.GetProperty("lastUsedUtc").ValueKind.ShouldBe(JsonValueKind.Null);
        (DateTime.Parse(entry.GetProperty("expiresUtc").GetString()!) - DateTime.Parse(entry.GetProperty("createdUtc").GetString()!))
            .ShouldBe(TimeSpan.FromDays(McpDefaults.TokenLifetimeDays));
    }

    [Test]
    public async Task A_used_token_shows_its_last_use_and_a_revoked_one_its_state()
    {
        using var owner = await StartAsync();
        var (id, key) = await McpApi.CreateTokenAsync(owner, visibility: "AllOrders");
        using var tool = _factory!.CreateClient();
        (await tool.SendAsync(McpApi.RawPost(key, ListBody))).StatusCode.ShouldBe(HttpStatusCode.OK);

        var used = (await OrderApi.GetJsonAsync(owner, McpApi.TokensPath))[0];
        (await owner.DeleteAsync($"{McpApi.TokensPath}/{id}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await owner.DeleteAsync($"{McpApi.TokensPath}/{id}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var revoked = (await OrderApi.GetJsonAsync(owner, McpApi.TokensPath))[0];

        used.GetProperty("lastUsedUtc").ValueKind.ShouldBe(JsonValueKind.String);
        used.GetProperty("visibility").GetString().ShouldBe("AllOrders");
        revoked.GetProperty("state").GetString().ShouldBe("Revoked");
        (await owner.DeleteAsync($"{McpApi.TokensPath}/{Guid.NewGuid()}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("tab\tlabel")]
    [TestCase("this label is far too long for a token, it has more than sixty characters")]
    public async Task A_bad_label_is_labelInvalid(string label)
    {
        using var owner = await StartAsync();

        var response = await owner.PostAsJsonAsync(McpApi.TokensPath, new { label });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await OrderApi.CodeOf(response)).ShouldBe("labelInvalid");
    }

    [Test]
    public async Task Ten_active_tokens_are_the_limit_and_a_revocation_frees_a_place()
    {
        using var owner = await StartAsync();
        var ids = new List<string>();
        for (var index = 0; index < McpDefaults.MaxActiveTokens; index++)
        {
            ids.Add((await McpApi.CreateTokenAsync(owner, $"Tool {index}")).Id);
        }

        var refused = await owner.PostAsJsonAsync(McpApi.TokensPath, new { label = "Eleven" });
        await owner.DeleteAsync($"{McpApi.TokensPath}/{ids[0]}");
        var accepted = await owner.PostAsJsonAsync(McpApi.TokensPath, new { label = "Eleven" });

        refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await OrderApi.CodeOf(refused)).ShouldBe("tooManyTokens");
        accepted.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Test]
    public async Task The_routes_need_the_session_and_writes_the_request_header()
    {
        using var owner = await StartAsync();
        using var anonymous = _factory!.CreateGuardedClient();
        using var withoutHeader = _factory.CreateClient();

        (await anonymous.GetAsync(McpApi.TokensPath)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.PostAsJsonAsync(McpApi.TokensPath, new { label = "x" })).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await withoutHeader.PostAsJsonAsync(McpApi.TokensPath, new { label = "x" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await OrderApi.GetJsonAsync(owner, McpApi.TokensPath)).GetArrayLength().ShouldBe(0);
    }

    private async Task<HttpClient> StartAsync()
    {
        _factory = new PenninoApiFactory();
        return await _factory.CreateSignedInClientAsync();
    }
}

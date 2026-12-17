// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Klacks.Common.Api.Core;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Presentation.Constants;
using Klacks.Pennino.Tests.Integration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// The owner's display preferences of Klacks.Common (<c>api/preferences</c>): stored per owner row 1, only Pennino's UI languages,
/// reads and writes need the session, writes also the request guard header.
/// </summary>
[TestFixture]
public class PreferencesApiTests
{
    private const string PreferencesPath = "/api/preferences";
    private const string ThemePath = "/api/preferences/theme";
    private const string LanguagePath = "/api/preferences/language";

    private PenninoApiFactory _factory = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _factory = new PenninoApiFactory();
    }

    [TearDown]
    public void TearDown() => _factory.Dispose();

    [Test]
    public async Task Nothing_is_stored_at_first_and_saved_values_are_returned()
    {
        using var client = await _factory.CreateSignedInClientAsync();

        var empty = await client.GetFromJsonAsync<JsonElement>(PreferencesPath);
        var theme = await client.PutAsJsonAsync(ThemePath, new { theme = "warm" });
        var language = await client.PutAsJsonAsync(LanguagePath, new { language = "en" });
        var stored = await client.GetFromJsonAsync<JsonElement>(PreferencesPath);

        empty.GetProperty("theme").ValueKind.ShouldBe(JsonValueKind.Null);
        empty.GetProperty("language").ValueKind.ShouldBe(JsonValueKind.Null);
        theme.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        language.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        stored.GetProperty("theme").GetString().ShouldBe("warm");
        stored.GetProperty("language").GetString().ShouldBe("en");
    }

    [Test]
    public async Task A_language_Pennino_has_no_texts_for_and_an_unknown_theme_are_refused()
    {
        using var client = await _factory.CreateSignedInClientAsync();

        var french = await client.PutAsJsonAsync(LanguagePath, new { language = "fr" });
        var sepia = await client.PutAsJsonAsync(ThemePath, new { theme = "sepia" });
        var stored = await client.GetFromJsonAsync<JsonElement>(PreferencesPath);

        french.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        sepia.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        stored.GetProperty("language").ValueKind.ShouldBe(JsonValueKind.Null);
        stored.GetProperty("theme").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Test]
    public async Task A_write_with_the_session_but_without_the_header_is_403_and_stores_nothing()
    {
        using var client = await _factory.CreateSignedInClientAsync();
        client.DefaultRequestHeaders.Remove(RequestGuardHeaders.RequiredHeaderName);

        var theme = await client.PutAsJsonAsync(ThemePath, new { theme = "dark" });
        var language = await client.PutAsJsonAsync(LanguagePath, new { language = "en" });
        var stored = await client.GetFromJsonAsync<JsonElement>(PreferencesPath);

        theme.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        language.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        stored.GetProperty("theme").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Test]
    public async Task Without_a_session_reads_and_writes_are_401()
    {
        using var client = _factory.CreateGuardedClient(allowAutoRedirect: false);

        (await client.GetAsync(PreferencesPath)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await client.PutAsJsonAsync(ThemePath, new { theme = "dark" })).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await client.PutAsJsonAsync(LanguagePath, new { language = "de" })).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public void The_preferences_belong_to_the_one_owner_row()
    {
        using var scope = _factory.Services.CreateScope();

        scope.ServiceProvider.GetRequiredService<ICurrentOwnerId>().Value.ShouldBe(SingleRowIds.OwnerAccount);
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Klacks.Pennino.Tests.Integration;
using Shouldly;

namespace Klacks.Pennino.Tests.Api;

/// <summary>
/// The owner's own details (<c>api/settings/profile</c>).
/// </summary>
[TestFixture]
public class ProfileApiTests
{
    private const string ProfilePath = "/api/settings/profile";

    private PenninoApiFactory _factory = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _factory = new PenninoApiFactory(services: OrderApi.Preview(new StubPreviewConverter()));
    }

    [TearDown]
    public void TearDown() => _factory.Dispose();

    [Test]
    public async Task Without_saved_details_the_profile_is_empty_german_and_swiss_and_lists_the_choices()
    {
        using var client = await _factory.CreateSignedInClientAsync();

        var profile = await OrderApi.GetJsonAsync(client, ProfilePath);

        profile.Text("sender").ShouldBeEmpty();
        profile.Text("language").ShouldBe("de");
        profile.Text("country").ShouldBe("CH");
        profile.GetProperty("languages").EnumerateArray().Select(item => item.GetString()).ShouldBe(["de", "en", "fr", "it"]);
        profile.GetProperty("countries").EnumerateArray().Select(item => item.GetString()).ShouldContain("DE");
    }

    [Test]
    public async Task Saved_details_are_returned_trimmed_with_line_feeds()
    {
        using var client = await _factory.CreateSignedInClientAsync();

        var saved = await client.PutAsJsonAsync(ProfilePath, new { sender = " Hans Muster\r\nBahnhofstrasse 1 ", place = "Bern", signature = "Hans", language = "en" });
        await client.PutAsJsonAsync(ProfilePath, new { sender = "Hans Muster\nBahnhofstrasse 1", place = "Bern", country = "de", signature = "Hans", language = "fr" });
        var profile = await OrderApi.GetJsonAsync(client, ProfilePath);

        saved.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await saved.Content.ReadFromJsonAsync<JsonElement>()).Text("sender").ShouldBe("Hans Muster\nBahnhofstrasse 1");
        profile.Text("place").ShouldBe("Bern");
        profile.Text("language").ShouldBe("fr");
        profile.Text("country").ShouldBe("DE");
    }

    [Test]
    public async Task An_unknown_language_or_country_is_400_and_a_write_without_the_header_is_403()
    {
        using var client = await _factory.CreateSignedInClientAsync();
        using var bare = _factory.CreateClient();

        var badLanguage = await client.PutAsJsonAsync(ProfilePath, new { language = "es" });
        var badCountry = await client.PutAsJsonAsync(ProfilePath, new { language = "de", country = "XX" });
        var noHeader = await bare.PutAsJsonAsync(ProfilePath, new { language = "de" });

        badLanguage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await OrderApi.CodeOf(badLanguage)).ShouldBe("invalidLanguage");
        badCountry.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await OrderApi.CodeOf(badCountry)).ShouldBe("invalidCountry");
        noHeader.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}

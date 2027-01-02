// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net.Http.Json;
using CogiArt.Common.Api.AboutMe;
using CogiArt.Common.Api.Llm.Masking;
using CogiArt.Dictor.Tests.Api;
using CogiArt.Dictor.Tests.Integration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;

namespace CogiArt.Dictor.Tests.AboutMe;

/// <summary>What Dictor takes from the house for replacing, how long it counts, and when nothing may leave. All values are invented.</summary>
[TestFixture]
public class DictorMaskValuesTests
{
    private static readonly LlmMaskValue[] Given =
    [
        new(LlmMaskKind.Name, "Zoë Beispül"), new(LlmMaskKind.Name, "Zozo"), new(LlmMaskKind.Address, "Im Winkel 7"),
        new(LlmMaskKind.Address, "3998"), new(LlmMaskKind.Phone, "+41 44 555 01 23"),
    ];

    private readonly MarkerAboutMeReader _house = new();
    private DictorApiFactory _factory = null!;
    private ILlmMaskValueSource _source = null!;

    [SetUp]
    public async Task SetUp()
    {
        await TestDatabase.ResetAsync();
        _house.Now = Details("Zoë", "Im Winkel 7");
        _factory = new DictorApiFactory(services: services =>
        {
            services.RemoveAll<IAboutMeReader>();
            services.AddSingleton<IAboutMeReader>(_house);
        });
        _source = _factory.Services.GetRequiredService<ILlmMaskValueSource>();
    }

    [TearDown]
    public void TearDown() => _factory.Dispose();

    [Test]
    public async Task The_letterhead_details_are_replaced_and_town_and_country_are_not() =>
        (await ReadAsync()).ShouldBe(Given);

    [Test]
    public async Task The_last_values_count_while_the_house_does_not_answer()
    {
        await ReadAsync();
        _house.Now = new AboutMeDetails(new Dictionary<AboutMeKind, IReadOnlyList<string>>(), unreachable: true);

        (await ReadAsync()).ShouldBe(Given);
    }

    [Test]
    public async Task A_changed_value_comes_last_and_the_old_one_still_counts()
    {
        await ReadAsync();
        _house.Now = Details("Zoë", "Am Hang 9");

        (await ReadAsync()).ShouldBe([.. Given, new LlmMaskValue(LlmMaskKind.Address, "Am Hang 9")]);
    }

    [Test]
    public async Task All_are_forgotten_when_the_house_answers_without_any()
    {
        await ReadAsync();
        _house.Now = AboutMeDetails.Empty;

        (await ReadAsync()).ShouldNotBeNull().ShouldBeEmpty();
    }

    [Test]
    public async Task What_the_house_no_longer_gives_is_forgotten_while_the_rest_counts()
    {
        await ReadAsync();
        _house.Now = new AboutMeDetails(new Dictionary<AboutMeKind, IReadOnlyList<string>> { [AboutMeKind.CallName] = ["Zozo"] });

        (await ReadAsync()).ShouldBe([new LlmMaskValue(LlmMaskKind.Name, "Zozo")]);
    }

    [Test]
    public async Task The_signature_gives_its_postal_code_too()
    {
        _house.Now = AboutMeDetails.Empty;
        using var client = await _factory.CreateSignedInClientAsync();
        (await client.PutAsJsonAsync("/api/settings/profile", new { sender = "", place = "", signature = "Zoë Beispül\nIm Winkel 7\n3998 Musterwil", language = "de" })).EnsureSuccessStatusCode();

        (await ReadAsync()).ShouldNotBeNull().ShouldContain(new LlmMaskValue(LlmMaskKind.Address, "3998"));
    }

    [Test]
    public async Task A_connected_house_that_was_never_read_makes_them_unknown()
    {
        _house.Now = new AboutMeDetails(new Dictionary<AboutMeKind, IReadOnlyList<string>>(), unreachable: true);

        (await ReadAsync()).ShouldBeNull();
    }

    private async Task<IReadOnlyList<LlmMaskValue>?> ReadAsync() => await _source.ReadAsync(CancellationToken.None);

    private static AboutMeDetails Details(string first, string street) => new(new Dictionary<AboutMeKind, IReadOnlyList<string>>
    {
        [AboutMeKind.FirstName] = [first],
        [AboutMeKind.LastName] = ["Beispül"],
        [AboutMeKind.CallName] = ["Zozo"],
        [AboutMeKind.Street] = [street],
        [AboutMeKind.PostalCode] = ["3998"],
        [AboutMeKind.HomeTown] = ["Musterwil"],
        [AboutMeKind.Country] = ["Schweiz"],
        [AboutMeKind.Phone] = ["work" + AboutMeKinds.LabelSeparator + "+41 44 555 01 23"],
    });
}

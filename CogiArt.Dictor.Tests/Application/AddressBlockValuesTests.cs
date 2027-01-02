// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.Llm.Masking;
using CogiArt.Dictor.Api.Application.Masking;
using Shouldly;

namespace CogiArt.Dictor.Tests.Application;

/// <summary>What of an address is replaced before a text goes to a model in the cloud, and what stays readable.</summary>
[TestFixture]
public class AddressBlockValuesTests
{
    [TestCase("Anna Müsterli", "Anna Müsterli")]
    [TestCase("Frau Anna Müsterli", "Anna Müsterli")]
    [TestCase("Herrn Dr. Beat von Beispiel", "Beat von Beispiel")]
    [TestCase("Herr und Frau Müsterli", "Müsterli")]
    [TestCase("z. Hd. Frau Müsterli", "Müsterli")]
    [TestCase("Madame Zoé Exemple", "Zoé Exemple")]
    [TestCase("Anna Müsterli, Leiterin", "Anna Müsterli")]
    [TestCase("Frau Huber", "Huber")]
    [TestCase("Herr Beat Müller", "Beat Müller")]
    public void A_person_is_a_name_without_title_and_function(string line, string name) =>
        AddressBlockValues.Read(line).ShouldBe([new LlmMaskValue(LlmMaskKind.Name, name)]);

    [TestCase("Personalabteilung")]
    [TestCase("Kommunale Verwaltung")]
    [TestCase("Sehr geehrte Damen und Herren")]
    [TestCase("An die Verwaltung")]
    [TestCase("Damen Herren")]
    [TestCase("anna@example.ch")]
    [TestCase("NAME-0001")]
    [TestCase("")]
    [TestCase(null)]
    public void A_line_that_names_nobody_gives_nothing(string? line) =>
        AddressBlockValues.Read(line).ShouldBeEmpty();

    [Test]
    public void A_company_counts_as_its_whole_line_only() =>
        AddressBlockValues.Read("Garten Müsterli AG").ShouldBe([new LlmMaskValue(LlmMaskKind.Name, "Garten Müsterli AG", WholeOnly: true)]);

    [TestCase("Frau Anna Koch", "Anna Koch")]
    [TestCase("Rose Müsterli", "Rose Müsterli")]
    public void A_name_with_an_ordinary_word_counts_as_a_whole_only(string line, string name) =>
        AddressBlockValues.Read(line).ShouldBe([new LlmMaskValue(LlmMaskKind.Name, name, WholeOnly: true)]);

    [Test]
    public void An_ordinary_word_alone_is_no_value() =>
        AddressBlockValues.Read("Frau Sommer").ShouldBeEmpty();

    [Test]
    public void Town_and_country_of_a_recipient_stay_readable() =>
        AddressBlockValues.Read("Garten Müsterli AG\r\nFrau Anna Müsterli\r\nIm Chratz 5b\r\n3997 Musterfeld\r\nSchweiz").ShouldBe(
        [
            new LlmMaskValue(LlmMaskKind.Name, "Garten Müsterli AG", WholeOnly: true),
            new LlmMaskValue(LlmMaskKind.Name, "Anna Müsterli"),
            new LlmMaskValue(LlmMaskKind.Address, "Im Chratz 5b"),
        ]);

    [Test]
    public void The_own_address_gives_its_postal_code_too() =>
        AddressBlockValues.Read("Anna Müsterli\n12 bis rue Exemple\n12 rue Exemple\nCH-3997 Musterfeld", withPostalCode: true).ShouldBe(
        [
            new LlmMaskValue(LlmMaskKind.Name, "Anna Müsterli"),
            new LlmMaskValue(LlmMaskKind.Address, "12 bis rue Exemple"),
            new LlmMaskValue(LlmMaskKind.Address, "12 rue Exemple"),
            new LlmMaskValue(LlmMaskKind.Address, "3997"),
        ]);

    [Test]
    public void A_town_without_a_street_is_no_name() =>
        AddressBlockValues.Read("Anna Müsterli\nBad Musterfeld").ShouldBe([new LlmMaskValue(LlmMaskKind.Name, "Anna Müsterli")]);
}

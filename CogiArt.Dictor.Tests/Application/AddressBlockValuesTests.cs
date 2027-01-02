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
    [TestCase("Frau Doktor Huber", "Huber")]
    [TestCase("Herrn Direktor Beat Huber", "Beat Huber")]
    [TestCase("Müsterli", "Müsterli")]
    [TestCase("Dr. med. Jan de Vries", "Jan de Vries")]
    [TestCase("Dr.med. Jan de Vries", "Jan de Vries")]
    [TestCase("Prof. Dr. iur. Eva Roth", "Eva Roth")]
    [TestCase("lic. phil. Eva Roth", "Eva Roth")]
    [TestCase("Dipl.-Ing. ETH Eva Roth", "Eva Roth")]
    [TestCase("Eva Roth MSc", "Eva Roth")]
    [TestCase("Eva Roth, MSc", "Eva Roth")]
    [TestCase("Müsterli, Hans", "Hans Müsterli")]
    [TestCase("von Müsterli, Dr. Hans", "Hans von Müsterli")]
    [TestCase("Müsterli, Leiterin", "Müsterli")]
    [TestCase("Anna Maria von der Mühll", "Anna Maria von der Mühll")]
    [TestCase("Herr Beat Müller", "Beat Müller")]
    public void A_person_is_a_name_without_title_and_function(string line, string name) =>
        AddressBlockValues.Read(line).ShouldBe([new LlmMaskValue(LlmMaskKind.Name, name)]);

    [TestCase("Personalabteilung")]
    [TestCase("Kommunale Verwaltung")]
    [TestCase("Sehr geehrte Damen und Herren")]
    [TestCase("An die Verwaltung")]
    [TestCase("Damen Herren")]
    [TestCase("Damen und Herren")]
    [TestCase("Human Resources")]
    [TestCase("Vermieterin")]
    [TestCase("Herr")]
    [TestCase("Herrn Direktor")]
    [TestCase("Madame la Directrice")]
    [TestCase("Monsieur le Maire")]
    [TestCase("le Maire")]
    [TestCase("anna@example.ch")]
    [TestCase("NAME-0001")]
    [TestCase("")]
    [TestCase(null)]
    public void A_line_that_names_nobody_gives_nothing(string? line) =>
        AddressBlockValues.Read(line).ShouldBeEmpty();

    [TestCase("Anna Müsterli und Beat Probe", "Anna Müsterli", "Beat Probe")]
    [TestCase("Anna Müsterli & Beat Müsterli", "Anna Müsterli", "Beat Müsterli")]
    [TestCase("Anna und Beat Müsterli", "Anna Müsterli", "Beat Müsterli")]
    [TestCase("Madame Zoé Exemple et Monsieur Luc Exemple", "Zoé Exemple", "Luc Exemple")]
    [TestCase("Ms Zoe Sample and Mr Luke Sample", "Zoe Sample", "Luke Sample")]
    [TestCase("Signora Zoe Esempio e Signor Luca Esempio", "Zoe Esempio", "Luca Esempio")]
    public void Two_people_in_one_line_are_two_names(string line, string first, string second) =>
        AddressBlockValues.Read(line).ShouldBe([new LlmMaskValue(LlmMaskKind.Name, first), new LlmMaskValue(LlmMaskKind.Name, second)]);

    [TestCase("Müsterli AG, Frau Huber", "Müsterli AG", "Huber")]
    [TestCase("Restaurant Sonne, Herr Peter Probe", "Restaurant Sonne", "Peter Probe")]
    public void A_person_behind_the_name_of_a_business_is_a_name_too(string line, string business, string person) =>
        AddressBlockValues.Read(line).ShouldBe([new LlmMaskValue(LlmMaskKind.Name, business, WholeOnly: true), new LlmMaskValue(LlmMaskKind.Name, person)]);

    [Test]
    public void A_company_counts_as_its_whole_line_only() =>
        AddressBlockValues.Read("Garten Müsterli AG").ShouldBe([new LlmMaskValue(LlmMaskKind.Name, "Garten Müsterli AG", WholeOnly: true)]);

    [TestCase("Frau Anna Koch", "Anna Koch")]
    [TestCase("Rose Müsterli", "Rose Müsterli")]
    public void A_name_with_an_ordinary_word_counts_as_a_whole_only(string line, string name) =>
        AddressBlockValues.Read(line).ShouldBe([new LlmMaskValue(LlmMaskKind.Name, name, WholeOnly: true)]);

    [TestCase("Hotel Bellevue")]
    [TestCase("Garage Huber")]
    [TestCase("Müsterli & Söhne")]
    [TestCase("Meier, Müsterli & Partner")]
    [TestCase("Liegenschaftsverwaltung Huber & Söhne")]
    [TestCase("Gasthof zum Goldenen Löwen")]
    [TestCase("Gemeinde Musterfeld")]
    [TestCase("Architekturbüro Müsterli & Partner")]
    [TestCase("Hôtel du Lac")]
    [TestCase("Farmacia Esempio")]
    [TestCase("Church of Example")]
    public void A_name_that_begins_with_a_kind_of_business_counts_as_a_whole_only(string line) =>
        AddressBlockValues.Read(line).ShouldBe([new LlmMaskValue(LlmMaskKind.Name, line, WholeOnly: true)]);

    [Test]
    public void A_kind_of_business_alone_is_no_value() =>
        AddressBlockValues.Read("Gemeinde").ShouldBeEmpty();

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

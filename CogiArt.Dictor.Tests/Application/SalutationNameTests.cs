// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Services;
using Shouldly;

namespace CogiArt.Dictor.Tests.Application;

/// <summary>After a form of address only the family name stands, where the name is one that went out as a code.</summary>
[TestFixture]
public class SalutationNameTests
{
    private static readonly string[] Known =
    [
        "Anna Müsterli", "Eva Müsterli", "Beat Müsterli", "Jan de Vries", "Mia van der Probe", "Zoé Exemple", "Luca Esempio", "Zoe Sample",
        "Anna García López", "Nguyen Van An", "Anna Maria Müsterli", "Huber",
    ];

    [TestCase("Sehr geehrte Frau Anna Müsterli", "Sehr geehrte Frau Müsterli")]
    [TestCase("Sehr geehrter Herr Dr. Jan de Vries,", "Sehr geehrter Herr Dr. de Vries,")]
    [TestCase("Guten Tag Frau Mia van der Probe", "Guten Tag Frau van der Probe")]
    [TestCase("Chère Madame Zoé Exemple,", "Chère Madame Exemple,")]
    [TestCase("Gentile Signor Luca Esempio", "Gentile Signor Esempio")]
    [TestCase("Dear Ms Zoe Sample", "Dear Ms Sample")]
    [TestCase("Sehr geehrte Frau Anna Müsterli, sehr geehrter Herr Beat Müsterli", "Sehr geehrte Frau Müsterli, sehr geehrter Herr Müsterli")]
    public void Only_the_family_name_stays_after_a_form_of_address(string salutation, string expected)
    {
        SalutationName.Shorten(salutation, Known, string.Empty).ShouldBe(expected);
        SalutationName.ShortenInMail($"Betreff: Termin\n\n{salutation}\n\nFrau Anna Müsterli kommt.", Known, string.Empty)
            .ShouldBe($"Betreff: Termin\n\n{expected}\n\nFrau Anna Müsterli kommt.");
    }

    [TestCase("Sehr geehrte Frau Anna Müsterli und Frau Eva Müsterli")]
    [TestCase("Sehr geehrte Frau Anna García López")]
    [TestCase("Sehr geehrter Herr Nguyen Van An")]
    [TestCase("Sehr geehrte Frau Anna Maria Müsterli")]
    [TestCase("Sehr geehrte Frau Anna Unbekannt")]
    [TestCase("Sehr geehrte Frau Anna Müsterlin")]
    [TestCase("Sehr geehrte Frau Huber")]
    [TestCase("Guten Tag Anna Müsterli")]
    [TestCase("Sehr geehrte Damen und Herren")]
    public void Every_other_salutation_stays_as_it_is(string salutation)
    {
        SalutationName.Shorten(salutation, Known, string.Empty).ShouldBe(salutation);
        SalutationName.ShortenInMail(salutation, Known, string.Empty).ShouldBe(salutation);
    }

    [TestCase("Beginne mit «Sehr geehrte Frau Anna Müsterli».", "Sehr geehrte Frau Anna Müsterli,")]
    [TestCase("Anrede: Frau Anna Müsterli", "Sehr geehrte Frau Anna Müsterli,")]
    [TestCase("Bitte mit vollem Namen anreden.", "Sehr geehrte Frau Anna Müsterli,")]
    [TestCase("Anrede mit Vor- und Nachnamen", "Sehr geehrte Frau Anna Müsterli,")]
    [TestCase("Salue-la avec son nom complet.", "Sehr geehrte Frau Anna Müsterli,")]
    [TestCase("Salutala con nome e cognome.", "Sehr geehrte Frau Anna Müsterli,")]
    [TestCase("Address her by her full name.", "Sehr geehrte Frau Anna Müsterli,")]
    [TestCase("Sprich sie mit vollem Namen an.", "Sehr geehrte Frau Anna Müsterli,")]
    [TestCase("Rede sie bitte mit dem ganzen Namen an.", "Sehr geehrte Frau Anna Müsterli,")]
    [TestCase("Anrede mit Vor- und Nachnamen, nicht nur Nachname.", "Sehr geehrte Frau Anna Müsterli,")]
    [TestCase("Bitte nicht nur mit dem Nachnamen anreden.", "Sehr geehrte Frau Anna Müsterli,")]
    [TestCase("Sprich sie nicht mit vollem Namen an.", "Sehr geehrte Frau Müsterli,")]
    [TestCase("Sprich das Thema an. Unterschreibe mit vollem Namen.", "Sehr geehrte Frau Müsterli,")]
    [TestCase("Bitte nicht mit vollem Namen anreden.", "Sehr geehrte Frau Müsterli,")]
    [TestCase("Unterschreibe mit vollem Namen. Anrede förmlich.", "Sehr geehrte Frau Müsterli,")]
    [TestCase("Mail an Frau Anna Müsterli.", "Sehr geehrte Frau Müsterli,")]
    public void A_salutation_with_the_whole_name_in_the_order_stays(string order, string expected)
    {
        SalutationName.Shorten("Sehr geehrte Frau Anna Müsterli,", Known, order).ShouldBe(expected);
        SalutationName.ShortenInMail("Sehr geehrte Frau Anna Müsterli,", Known, order).ShouldBe(expected);
    }

    [TestCase("An: anna@example.com\r\nBetreff: Termin\r\n\r\nLiebe Frau Anna Müsterli\r\nText", "An: anna@example.com\r\nBetreff: Termin\r\n\r\nLiebe Frau Müsterli\r\nText")]
    [TestCase("Objet : Visite\n\nMadame Zoé Exemple,\nTexte", "Objet : Visite\n\nMadame Exemple,\nTexte")]
    [TestCase("**Betreff:** Termin\n\nLiebe Frau Anna Müsterli", "**Betreff:** Termin\n\nLiebe Frau Müsterli")]
    [TestCase("**Betreff**: Termin\n\nLiebe Frau Anna Müsterli", "**Betreff**: Termin\n\nLiebe Frau Müsterli")]
    public void The_lines_before_the_salutation_of_an_email_are_passed_over(string body, string expected) =>
        SalutationName.ShortenInMail(body, Known, string.Empty).ShouldBe(expected);

    [TestCase("Betreff: Termin\n\nSehr geehrte Frau Müsterli,\n\nText", new[] { "Frau Müsterli" })]
    [TestCase("Betreff: Termin\r\n\r\nLiebe Frau Müsterli, lieber Herr Beispül\r\nText", new[] { "Frau Müsterli", "Herr Beispül" })]
    [TestCase("Sehr geehrte Frau Müsterli\nSehr geehrter Herr Beispül\n\nText", new[] { "Frau Müsterli", "Herr Beispül" })]
    [TestCase("Madame Exemple,\nTexte", new[] { "Madame Exemple" })]
    [TestCase("Sehr geehrte Damen und Herren\n\nFrau Müsterli kommt.", new string[0])]
    [TestCase("# Titel\n\nSehr geehrte Frau Müsterli", new string[0])]
    [TestCase("", new string[0])]
    public void Whom_an_email_addresses_is_read_from_its_salutation(string body, string[] expected) =>
        SalutationName.AddressedInMail(body).ShouldBe(expected);

    [TestCase("Betreff: Frau Anna Müsterli\n\nGuten Tag\n\nFrau Anna Müsterli kommt.")]
    [TestCase("# Titel\n\nSehr geehrte Frau Anna Müsterli")]
    [TestCase("Frau Anna Müsterli hat heute angerufen.")]
    [TestCase("")]
    public void A_text_without_a_salutation_in_that_line_stays_as_it_is(string body) =>
        SalutationName.ShortenInMail(body, Known, string.Empty).ShouldBe(body);

    [TestCase("Sehr geehrte Frau Anna Müsterli,\r\nsehr geehrter Herr Jan de Vries,\r\nText", "Sehr geehrte Frau Müsterli,\r\nsehr geehrter Herr de Vries,\r\nText")]
    [TestCase("Madame Zoé Exemple,\nMonsieur Luca Esempio,\n\nTexte", "Madame Exemple,\nMonsieur Esempio,\n\nTexte")]
    [TestCase("Sehr geehrte Frau Anna Müsterli,\nHerr Jan de Vries kommt morgen.", "Sehr geehrte Frau Müsterli,\nHerr Jan de Vries kommt morgen.")]
    [TestCase("Sehr geehrte Frau Anna Müsterli,\nsehr geehrte Frau Eva Müsterli,", "Sehr geehrte Frau Anna Müsterli,\nsehr geehrte Frau Eva Müsterli,")]
    public void Two_salutation_lines_below_each_other_count_together(string body, string expected) =>
        SalutationName.ShortenInMail(body, Known, string.Empty).ShouldBe(expected);

    [Test]
    public void Nothing_is_shortened_without_a_salutation() =>
        SalutationName.Shorten(null, Known, string.Empty).ShouldBeNull();
}

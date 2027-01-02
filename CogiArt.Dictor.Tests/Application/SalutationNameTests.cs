// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Services;
using Shouldly;

namespace CogiArt.Dictor.Tests.Application;

/// <summary>After a form of address only the family name of the recipient stands, whatever the model wrote.</summary>
[TestFixture]
public class SalutationNameTests
{
    [TestCase("Sehr geehrte Frau Anna Müsterli", "Anna Müsterli", "Sehr geehrte Frau Müsterli")]
    [TestCase("Sehr geehrte Frau Anna Maria Müsterli,", "Frau Anna Maria Müsterli", "Sehr geehrte Frau Müsterli,")]
    [TestCase("Sehr geehrter Herr Jan de Vries", "Dr. med. Jan de Vries", "Sehr geehrter Herr de Vries")]
    [TestCase("Sehr geehrter Herr Dr. Jan de Vries", "Dr. med. Jan de Vries", "Sehr geehrter Herr Dr. de Vries")]
    [TestCase("Sehr geehrte Frau Anna Maria von der Mühll", "Anna Maria von der Mühll", "Sehr geehrte Frau von der Mühll")]
    [TestCase("Sehr geehrte Frau Anna Koch", "Anna Koch", "Sehr geehrte Frau Koch")]
    [TestCase("Chère Madame Zoé Exemple,", "Madame Zoé Exemple", "Chère Madame Exemple,")]
    [TestCase("Gentile Signor Luca Esempio", "Signor Luca Esempio", "Gentile Signor Esempio")]
    [TestCase("Dear Ms Zoe Sample", "Ms Zoe Sample", "Dear Ms Sample")]
    [TestCase("Dear Mr. Luke Sample", "Luke Sample", "Dear Mr. Sample")]
    [TestCase("Sehr geehrte Frau Anna Meier, sehr geehrter Herr Beat Probe", "Anna Meier und Beat Probe", "Sehr geehrte Frau Meier, sehr geehrter Herr Probe")]
    [TestCase("Sehr geehrte Frau Anna Meier, sehr geehrter Herr Beat Meier", "Anna und Beat Meier", "Sehr geehrte Frau Meier, sehr geehrter Herr Meier")]
    [TestCase("Sehr geehrte Frau Anna Müsterli", "Muster AG\nFrau Anna Müsterli\nIm Chratz 5\n3997 Musterfeld", "Sehr geehrte Frau Müsterli")]
    public void Only_the_family_name_stays_after_a_form_of_address(string salutation, string recipient, string expected) =>
        SalutationName.Shorten(salutation, recipient).ShouldBe(expected);

    [TestCase("Guten Tag Anna Müsterli", "Anna Müsterli")]
    [TestCase("Liebe Anna", "Anna Müsterli")]
    [TestCase("Sehr geehrte Frau Müsterli", "Anna Müsterli")]
    [TestCase("Sehr geehrte Damen und Herren", "Muster AG")]
    [TestCase("Sehr geehrte Frau Anna Müsterlin", "Anna Müsterli")]
    [TestCase("Sehr geehrte Frau Zoë Probe", null)]
    [TestCase(null, "Anna Müsterli")]
    public void Every_other_salutation_stays_as_it_is(string? salutation, string? recipient) =>
        SalutationName.Shorten(salutation, recipient).ShouldBe(salutation);
}

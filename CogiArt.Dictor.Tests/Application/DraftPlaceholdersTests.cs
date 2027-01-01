// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Enums;
using Shouldly;

namespace CogiArt.Dictor.Tests.Application;

/// <summary>
/// Finding and replacing Auditus placeholders. The accepted shapes follow CogiArt.Auditus
/// <c>Domain/Services/Assistant/Pseudonymization/PseudonymTokenShape.cs</c> and <c>PseudonymRestorer.cs</c>: prefixes NAME, MAIL, TEL,
/// URL, IBAN, AHV, REF, ADDR, an ASCII hyphen, four digits, an optional name part and, after a name, an optional possessive s.
/// </summary>
[TestFixture]
public class DraftPlaceholdersTests
{
    private static readonly Dictionary<string, string> Values = new(StringComparer.Ordinal)
    {
        ["NAME-0001"] = "Anna Muster",
        ["NAME-0001-1"] = "Anna",
        ["MAIL-0001"] = "anna@example.ch",
    };

    [TestCase("NAME-0001")]
    [TestCase("NAME-0001-1")]
    [TestCase("MAIL-0001")]
    [TestCase("TEL-0001")]
    [TestCase("URL-0001")]
    [TestCase("IBAN-0001")]
    [TestCase("AHV-0001")]
    [TestCase("REF-9999")]
    [TestCase("ADDR-0001")]
    public void Every_auditus_kind_is_a_placeholder(string token) =>
        Find($"Text {token} Text").ShouldBe([token]);

    [TestCase("(NAME-0001)")]
    [TestCase("\"NAME-0001\".")]
    [TestCase("NAME-0001,")]
    [TestCase("NAME-0001:")]
    [TestCase("«NAME-0001»")]
    [TestCase("NAME-0001\n")]
    [TestCase("-NAME-0001-")]
    public void A_placeholder_inside_punctuation_is_found(string text) =>
        Find(text).ShouldBe(["NAME-0001"]);

    [TestCase("EMAIL-0001")]
    [TestCase("PHONE-0001")]
    [TestCase("ADDRESS-0001")]
    [TestCase("name-0001")]
    [TestCase("Name-0001")]
    [TestCase("NAME-001")]
    [TestCase("NAME-00012")]
    [TestCase("xNAME-0001")]
    [TestCase("1NAME-0001")]
    [TestCase("NAME-0001x")]
    [TestCase("NAME\u20110001")]
    [TestCase("MAIL-0001s")]
    [TestCase("NAME-\u0660\u0660\u0660\u0661")]
    public void Other_shapes_and_unknown_kinds_are_no_placeholder(string text) =>
        Find(text).ShouldBeEmpty();

    [Test]
    public void A_possessive_s_after_a_name_belongs_to_the_text() =>
        Find("NAME-0001s Brief und NAME-0001-1s Antwort").ShouldBe(["NAME-0001", "NAME-0001-1"]);

    [Test]
    public void A_name_and_its_name_part_are_two_placeholders_and_a_longer_part_is_cut_at_the_name() =>
        Find("NAME-0002 NAME-0002-1 NAME-0003-12").ShouldBe(["NAME-0002", "NAME-0002-1", "NAME-0003"]);

    [Test]
    public void Repeated_placeholders_are_listed_once_in_the_order_of_their_first_appearance() =>
        DraftPlaceholders.Find(
                "An NAME-0002",
                new DraftFields { Recipient = "NAME-0001\nMAIL-0001", Salutation = "Liebe NAME-0001-1" },
                "NAME-0001, NAME-0002 und MAIL-0001 und NAME-0001 wieder")
            .ShouldBe(["NAME-0002", "NAME-0001", "MAIL-0001", "NAME-0001-1"]);

    [Test]
    public void Placeholders_in_sheets_and_slides_are_found()
    {
        var fields = new DraftFields
        {
            Sheets =
            [
                new SheetPlan(
                    "REF-0001",
                    [new SheetColumn("TEL-0001", SheetColumnType.Text, null, false)],
                    [[SheetCell.OfText("NAME-0001")], [null]]),
            ],
            Slides =
            [
                new SlidePlan(SlideLayout.Title, "URL-0001", "IBAN-0001", Notes: "AHV-0001"),
                new SlidePlan(SlideLayout.Bullets, "T", Bullets: [new SlideBullet("MAIL-0001", 0)]),
                new SlidePlan(
                    SlideLayout.TwoColumn,
                    "T",
                    Left: new SlideColumn("NAME-0002", [new SlideBullet("NAME-0003", 0)]),
                    Right: new SlideColumn(null, [new SlideBullet("x", 0)])),
                new SlidePlan(SlideLayout.Table, "T", Columns: ["NAME-0004", "B"], Rows: [["NAME-0005", null]]),
            ],
        };

        DraftPlaceholders.Find(string.Empty, fields, string.Empty).ShouldBe(
            ["REF-0001", "TEL-0001", "NAME-0001", "URL-0001", "IBAN-0001", "AHV-0001", "MAIL-0001", "NAME-0002", "NAME-0003", "NAME-0004", "NAME-0005"]);
    }

    [Test]
    public void Replacing_is_exact_keeps_the_possessive_s_and_leaves_open_placeholders()
    {
        var text = "NAME-0001s Brief an NAME-0001-1 (MAIL-0001); NAME-0001, TEL-0001 offen; NAME-00012 bleibt.";

        DraftPlaceholders.Replace(text, Values)
            .ShouldBe("Anna Musters Brief an Anna (anna@example.ch); Anna Muster, TEL-0001 offen; NAME-00012 bleibt.");
    }

    [Test]
    public void Replacing_twice_with_the_same_values_changes_nothing_more()
    {
        var once = DraftPlaceholders.Replace("NAME-0001 und NAME-0001-1 und TEL-0001", Values);

        DraftPlaceholders.Replace(once, Values).ShouldBe(once);
    }

    [Test]
    public void A_value_that_looks_like_another_placeholder_is_not_replaced_again()
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal) { ["NAME-0001"] = "NAME-0002", ["NAME-0002"] = "Ben" };

        DraftPlaceholders.Replace("NAME-0001 NAME-0002", values).ShouldBe("NAME-0002 Ben");
    }

    private static IReadOnlyList<string> Find(string body) => DraftPlaceholders.Find(string.Empty, new DraftFields(), body);
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Resources;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Infrastructure.Llm;
using Shouldly;

namespace Klacks.Pennino.Tests.Application;

/// <summary>
/// The document language follows the recipient, never the language the person dictated in: an explicit request wins, then a
/// recipient country with one language, then (multilingual country) the model's choice from the address, else the default; a
/// language Pennino does not offer gives English with a note.
/// </summary>
[TestFixture]
public class DocumentLanguageRuleTests
{
    private const string Letter = """{"action":"draft","templateKey":"letter","language":"{0}"{1},"fields":{"subject":"S","salutation":"A","closing":"C"},"body":"Text"}""";

    private static string Answer(string language, string extra = "") => Letter.Replace("{0}", language).Replace("{1}", extra);

    [Test]
    public void A_german_instruction_to_a_recipient_in_the_uk_gives_english()
    {
        DocumentLanguageRule.Decide(null, "GB", "de").Language.ShouldBe("en");

        var draft = PlanAnswerParser.Parse(Answer("en", ",\"recipientCountry\":\"GB\""), "de").Plan!.Draft!;
        draft.Language.ShouldBe("en");
        draft.Fields.LanguageFallback.ShouldBeNull();
    }

    [Test]
    public void A_german_draft_for_a_recipient_in_the_uk_is_refused_for_the_retry()
    {
        var result = PlanAnswerParser.Parse(Answer("de", ",\"recipientCountry\":\"GB\""), "de");

        result.Plan.ShouldBeNull();
        result.Error!.ShouldContain("\"language\" must be \"en\" (English)");
        result.Error!.ShouldContain("recipient's country GB");
    }

    [Test]
    public void On_the_last_attempt_an_offered_language_of_the_model_is_kept()
    {
        var draft = PlanAnswerParser.Parse(Answer("de", ",\"recipientCountry\":\"GB\""), "de", strictLanguage: false).Plan!.Draft!;

        draft.Language.ShouldBe("de");
        draft.Fields.LanguageExpected.ShouldBe("en");
    }

    [TestCase("en", ",\"recipientCountry\":\"GB\"", true)]
    [TestCase("en", ",\"recipientCountry\":\"GB\"", false)]
    [TestCase("it", ",\"recipientCountry\":\"CH\"", false)]
    [TestCase("en", ",\"recipientCountry\":\"ES\"", false)]
    [TestCase("xx", ",\"recipientCountry\":\"ES\"", false)]
    public void A_draft_that_follows_the_rule_names_no_expected_language(string language, string extra, bool strict)
    {
        PlanAnswerParser.Parse(Answer(language, extra), "de", strict).Plan!.Draft!.Fields.LanguageExpected.ShouldBeNull();
    }

    [Test]
    public void A_french_instruction_without_recipient_keeps_the_default_language()
    {
        DocumentLanguageRule.Decide(null, null, "de").Language.ShouldBe("de");

        var refused = PlanAnswerParser.Parse(Answer("fr"), "de");
        refused.Error!.ShouldContain("\"language\" must be \"de\"");
        PlanAnswerParser.Parse(Answer("de"), "de").Plan!.Draft!.Language.ShouldBe("de");
    }

    [Test]
    public void An_explicit_request_for_french_wins()
    {
        var draft = PlanAnswerParser.Parse(Answer("fr", ",\"requestedLanguage\":\"fr\",\"recipientCountry\":\"DE\""), "de").Plan!.Draft!;

        draft.Language.ShouldBe("fr");
    }

    [Test]
    public void A_recipient_in_lugano_gets_italian_from_the_model_and_the_prompt_says_so()
    {
        DocumentLanguageRule.Decide(null, "CH", "de").Language.ShouldBeNull();

        PlanAnswerParser.Parse(Answer("it", ",\"recipientCountry\":\"CH\""), "de").Plan!.Draft!.Language.ShouldBe("it");
        PlanPrompt.Text.ShouldContain("Lugano Italian");
        PlanPrompt.Text.ShouldContain("the language the person writes or dictates in never decides");
    }

    [Test]
    public void A_recipient_in_spain_gets_english_with_a_note()
    {
        var decision = DocumentLanguageRule.Decide(null, "ES", "de");
        decision.Language.ShouldBe("en");
        decision.Fallback.ShouldBe("es");

        var draft = PlanAnswerParser.Parse(Answer("en", ",\"recipientCountry\":\"ES\""), "de").Plan!.Draft!;
        draft.Language.ShouldBe("en");
        draft.Fields.LanguageFallback.ShouldBe("es");
    }

    [Test]
    public void An_explicit_request_for_an_unoffered_language_gives_english_with_a_note()
    {
        var draft = PlanAnswerParser.Parse(Answer("en", ",\"requestedLanguage\":\"es\""), "de").Plan!.Draft!;

        draft.Language.ShouldBe("en");
        draft.Fields.LanguageFallback.ShouldBe("es");
    }

    [Test]
    public void A_recipient_in_china_gets_english_with_a_note_and_an_unlisted_country_the_default()
    {
        DocumentLanguageRule.Decide(null, "CN", "de").ShouldBe(new LanguageDecision("en", "zh"));
        DocumentLanguageRule.Decide(null, "KE", "fr").ShouldBe(new LanguageDecision("fr", null));
        PlanAnswerParser.Parse(Answer("en", ",\"recipientCountry\":\"KE\""), "de").Error!.ShouldContain("\"language\" must be \"de\"");
    }

    [TestCase(",\"recipientCountry\":\"Germany\"", "\"recipientCountry\"")]
    [TestCase(",\"requestedLanguage\":\"French\"", "\"requestedLanguage\"")]
    [TestCase(",\"requestedLanguage\":\"fra\"", "\"requestedLanguage\"")]
    public void A_malformed_code_is_refused(string extra, string reasonPart)
    {
        PlanAnswerParser.Parse(Answer("de", extra), "de").Error!.ShouldContain(reasonPart);
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Tests.Llm;
using Shouldly;

namespace CogiArt.Dictor.Tests.Application;

[TestFixture]
public class PlanAnswerParserTests
{
    [Test]
    public void A_letter_answer_gives_a_draft_plan_with_its_fields()
    {
        var result = PlanAnswerParser.Parse(PlanAnswers.Letter, "de");

        result.Error.ShouldBeNull();
        var draft = result.Plan!.Draft!;
        draft.TemplateKey.ShouldBe("letter");
        draft.Fields.Subject.ShouldBe("Kündigung des Mietvertrags");
        draft.Fields.Recipient.ShouldBe("Vermietung AG\nSeestrasse 5\n8002 Zürich");
        draft.Body.ShouldStartWith("Hiermit kündige ich");
    }

    [Test]
    public void Offer_totals_are_computed_by_the_server_and_model_totals_are_ignored()
    {
        var fields = PlanAnswerParser.Parse(PlanAnswers.Offer, "de").Plan!.Draft!.Fields;

        fields.Positions!.Select(position => position.LineTotal).ShouldBe([3600.00m, 50.00m]);
        fields.Total.ShouldBe(3650.00m);
        // An answer that names no currency leaves it open; the draft takes that of the country (OfferCurrency).
        fields.Currency.ShouldBeNull();
    }

    [Test]
    public void A_question_answer_gives_the_question()
    {
        PlanAnswerParser.Parse(PlanAnswers.Question, "de").Plan!.Question.ShouldBe("An wen geht der Brief?");
    }

    [Test]
    public void One_code_fence_around_the_answer_is_removed()
    {
        PlanAnswerParser.Parse("```json\n" + PlanAnswers.Question + "\n```", "de").Plan!.Question.ShouldNotBeNull();
    }

    [Test]
    public void Fields_the_template_does_not_use_are_dropped_and_the_default_language_applies()
    {
        var draft = PlanAnswerParser.Parse(
            """{"action":"draft","templateKey":"note","fields":{"title":"Protokoll","recipient":"X","positions":[]},"body":"Text"}""", "en")
            .Plan!.Draft!;

        draft.Fields.Title.ShouldBe("Protokoll");
        draft.Fields.Recipient.ShouldBeNull();
        draft.Fields.Positions.ShouldBeNull();
        draft.Language.ShouldBe("en");
    }

    [TestCase("not json at all", "not valid JSON")]
    [TestCase("Here is the answer: {\"action\":\"question\",\"question\":\"x\"}", "not valid JSON")]
    [TestCase("[1,2]", "one JSON object")]
    [TestCase("""{"action":"write"}""", "\"action\"")]
    [TestCase("""{"action":"question","question":""}""", "\"question\"")]
    [TestCase(PlanAnswers.UnknownTemplate, "Unknown templateKey \"invoice\"")]
    [TestCase("""{"action":"draft","templateKey":"letter","fields":{"subject":"S","salutation":"A"},"body":"x"}""", "\"closing\"")]
    [TestCase("""{"action":"draft","templateKey":"letter","fields":{"subject":"S","salutation":"A","closing":"C"},"body":""}""", "\"body\"")]
    [TestCase("""{"action":"draft","templateKey":"letter","fields":{"subject":1,"salutation":"A","closing":"C"},"body":"x"}""", "\"subject\" must be a string")]
    [TestCase("""{"action":"draft","templateKey":"note","language":"fr","fields":{"title":"T"},"body":"x"}""", "\"language\"")]
    [TestCase("""{"action":"draft","templateKey":"offer","fields":{"subject":"S","salutation":"A","closing":"C","positions":[]},"body":""}""", "\"positions\"")]
    [TestCase("""{"action":"draft","templateKey":"offer","fields":{"subject":"S","salutation":"A","closing":"C","positions":[{"description":"D","quantity":"3","unitPrice":1}]},"body":""}""", "\"quantity\" as a JSON number")]
    [TestCase("""{"action":"draft","templateKey":"offer","fields":{"subject":"S","salutation":"A","closing":"C","positions":[{"description":"D","quantity":0,"unitPrice":1}]},"body":""}""", "greater than 0")]
    [TestCase("""{"action":"draft","templateKey":"offer","fields":{"subject":"S","salutation":"A","closing":"C","currency":"Franken","positions":[{"description":"D","quantity":1,"unitPrice":1}]},"body":""}""", "\"currency\"")]
    public void An_invalid_answer_is_refused_with_its_reason(string answer, string reasonPart)
    {
        var result = PlanAnswerParser.Parse(answer, "de");

        result.Plan.ShouldBeNull();
        result.Error!.ShouldContain(reasonPart);
    }
}

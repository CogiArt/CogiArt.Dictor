// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Llm;
using Shouldly;

namespace Klacks.Pennino.Tests.Llm;

[TestFixture]
public class LlmAnswerParserTests
{
    [Test]
    public void The_strict_format_is_read()
    {
        var parsed = LlmAnswerParser.Parse(LetterAnswers.WellFormed).ShouldNotBeNull();

        parsed.Subject.ShouldBe("Kündigung des Mietvertrags");
        parsed.Salutation.ShouldBe("Sehr geehrte Frau Muster");
        parsed.Closing.ShouldBe("Freundliche Grüsse");
        parsed.Body.ShouldStartWith("Hiermit kündige ich");
    }

    [Test]
    public void A_fence_a_short_preface_bold_labels_and_german_labels_are_accepted()
    {
        const string answer = "```markdown\n**Betreff:** Offerte\n\n**Anrede:** Guten Tag\nGruss: Beste Grüsse\n\nText.\n```";

        var parsed = LlmAnswerParser.Parse(answer).ShouldNotBeNull();
        var withPreface = LlmAnswerParser.Parse("Gerne, hier ist der Brief:\n\n**Subject:** Offerte\n\nText.").ShouldNotBeNull();

        parsed.Subject.ShouldBe("Offerte");
        parsed.Salutation.ShouldBe("Guten Tag");
        parsed.Closing.ShouldBe("Beste Grüsse");
        parsed.Body.ShouldBe("Text.");
        withPreface.Subject.ShouldBe("Offerte");
        withPreface.Salutation.ShouldBeNull();
        withPreface.Body.ShouldBe("Text.");
    }

    [Test]
    public void The_body_keeps_its_markdown_and_escaped_numbers()
    {
        var parsed = LlmAnswerParser.Parse("Subject: S\n\n16\\. Dezember ist der Termin.\n\n| A | B |\n|---|---|\n| 1 | 2 |").ShouldNotBeNull();

        parsed.Body.ShouldBe("16\\. Dezember ist der Termin.\n\n| A | B |\n|---|---|\n| 1 | 2 |");
    }

    [TestCase("")]
    [TestCase("Just a letter without any header.\n\nSecond paragraph.")]
    [TestCase("Subject: Only a subject")]
    [TestCase("Salutation: Hallo\n\nBody without subject")]
    [TestCase("one\ntwo\nthree\nfour\nSubject: too late\n\nBody")]
    public void An_answer_without_subject_or_body_cannot_be_read(string answer)
    {
        LlmAnswerParser.Parse(answer).ShouldBeNull();
    }
}

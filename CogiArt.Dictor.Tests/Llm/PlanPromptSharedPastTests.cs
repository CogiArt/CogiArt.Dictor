// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Text.RegularExpressions;
using CogiArt.Dictor.Api.Infrastructure.Llm;
using Shouldly;

namespace CogiArt.Dictor.Tests.Llm;

/// <summary>
/// The planning prompt forbids inventing a shared past, an agreement or a promise the order does not name.
/// </summary>
[TestFixture]
public class PlanPromptSharedPastTests
{
    [Test]
    public void The_prompt_forbids_a_shared_past_agreements_and_promises_the_order_does_not_name()
    {
        // The rules are hard-wrapped; a sentence is looked for across line ends
        var prompt = Regex.Replace(PlanPrompt.Text, @"\s+", " ");

        prompt.ShouldContain("## No shared past, agreements or promises");
        prompt.ShouldContain("that neither the person's text nor an attachment names");
        prompt.ShouldContain("\"Herzlichen Dank für die gute Zusammenarbeit\"");
        prompt.ShouldContain("\"Thank you for your enquiry\"");
        prompt.ShouldContain("\"As discussed\"");
        prompt.ShouldContain("\"I will follow up on the open points\"");
        prompt.ShouldContain("in every document, e-mail, slide and speaker note");
        prompt.ShouldContain("Politeness never justifies an invented fact");
    }
}

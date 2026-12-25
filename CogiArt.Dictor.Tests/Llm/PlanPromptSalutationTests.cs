// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Infrastructure.Llm;
using Shouldly;

namespace CogiArt.Dictor.Tests.Llm;

/// <summary>
/// The planning prompt forbids guessing the gender of a person or the order of a name in a salutation.
/// </summary>
[TestFixture]
public class PlanPromptSalutationTests
{
    [Test]
    public void The_prompt_asks_for_a_neutral_salutation_when_name_order_or_gender_are_not_certain()
    {
        PlanPrompt.Text.ShouldContain("## Salutation with a name");
        PlanPrompt.Text.ShouldContain("A name alone never tells the gender");
        PlanPrompt.Text.ShouldContain("which part is the first name and which the family name");
        PlanPrompt.Text.ShouldContain("do not guess");
        PlanPrompt.Text.ShouldContain("\"Guten Tag Muster Alex\"");
        PlanPrompt.Text.ShouldContain("the full name exactly as given");
    }

    [Test]
    public void The_prompt_asks_for_the_formal_address_when_neither_form_is_clear()
    {
        PlanPrompt.Text.ShouldContain("## Formal or informal address");
        PlanPrompt.Text.ShouldContain("for example a brother or a friend");
        PlanPrompt.Text.ShouldContain("use the formal address");
        PlanPrompt.Text.ShouldContain("German \"Sie\"");
        PlanPrompt.Text.ShouldContain("French \"vous\"");
        PlanPrompt.Text.ShouldContain("Italian \"Lei\"");
        PlanPrompt.Text.ShouldContain("English stays neutral and polite");
        PlanPrompt.Text.ShouldContain("matches the salutation");
    }
}

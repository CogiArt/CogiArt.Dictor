// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Infrastructure.Llm;
using Shouldly;

namespace CogiArt.Dictor.Tests.Llm;

/// <summary>
/// The planning prompt offers Excel through the sheet template and PowerPoint through the slides template, and still names formats
/// Dictor cannot make.
/// </summary>
[TestFixture]
public class PlanPromptTests
{
    [Test]
    public void The_prompt_offers_the_sheet_template_and_no_longer_refuses_Excel()
    {
        PlanPrompt.Text.ShouldContain("- `sheet` (Xlsx):");
        PlanPrompt.Text.ShouldContain("You can make Excel workbooks");
        PlanPrompt.Text.ShouldNotContain("wants Excel, PowerPoint");
        PlanPrompt.Text.ShouldContain("Never write formulas");
    }

    [Test]
    public void The_prompt_offers_PowerPoint_through_the_slides_template()
    {
        PlanPrompt.Text.ShouldNotContain("PowerPoint is not available yet");
        PlanPrompt.Text.ShouldContain("- `slides` (Pptx):");
        PlanPrompt.Text.ShouldContain("PowerPoint decks (template `slides`)");
        PlanPrompt.Text.ShouldContain("## Slides (PowerPoint)");
        PlanPrompt.Text.ShouldContain("write numbers as formatted text");
        PlanPrompt.Text.ShouldContain("keep the slides the person did not ask");
        PlanPrompt.Text.ShouldContain("format cannot be made");
    }

    [Test]
    public void The_prompt_says_which_template_a_greeting_and_an_e_mail_get()
    {
        PlanPrompt.Text.ShouldContain("## Which template");
        PlanPrompt.Text.ShouldContain("without saying how it goes out, use `letter`");
        PlanPrompt.Text.ShouldContain("There is no template of its own for e-mail: use `markdown`");
        PlanPrompt.Text.ShouldContain("plain text without Markdown marks");
        TemplateCatalog.Find(TemplateKeys.Markdown)!.ModelDescription.ShouldContain("an e-mail");
        TemplateCatalog.Find(TemplateKeys.Letter)!.ModelDescription.ShouldContain("greeting");
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Llm;
using Shouldly;

namespace Klacks.Pennino.Tests.Llm;

/// <summary>
/// The planning prompt offers Excel through the sheet template and PowerPoint through the slides template, and still names formats
/// Pennino cannot make.
/// </summary>
[TestFixture]
public class PlanPromptTests
{
    [Test]
    public void The_prompt_offers_the_sheet_template_and_no_longer_refuses_Excel()
    {
        PlanPrompt.Text.ShouldContain("- `sheet` (Xlsx):");
        PlanPrompt.Text.ShouldContain("Pennino can make Excel workbooks");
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
        PlanPrompt.Text.ShouldContain("keep the slides the owner did not ask");
        PlanPrompt.Text.ShouldContain("cannot make that format");
    }
}

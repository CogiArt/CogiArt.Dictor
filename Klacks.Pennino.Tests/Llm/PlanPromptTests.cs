// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Infrastructure.Llm;
using Shouldly;

namespace Klacks.Pennino.Tests.Llm;

/// <summary>
/// The planning prompt offers Excel through the sheet template and says plainly that PowerPoint is not available yet.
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
    public void The_prompt_still_says_that_PowerPoint_is_not_available_yet()
    {
        PlanPrompt.Text.ShouldContain("PowerPoint is not available yet");
        PlanPrompt.Text.ShouldContain("Pennino cannot make");
    }
}

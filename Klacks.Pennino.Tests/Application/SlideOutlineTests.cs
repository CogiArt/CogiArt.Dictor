// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Mcp;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Tests.Documents;
using Shouldly;

namespace Klacks.Pennino.Tests.Application;

/// <summary>
/// The text outline of a deck that an MCP tool reads: one block per slide, and the MCP cap cuts it only between slides.
/// </summary>
[TestFixture]
public class SlideOutlineTests
{
    [Test]
    public void Every_slide_is_one_block_with_its_number_title_and_content()
    {
        var outline = SlideOutline.Write(SampleDecks.Ordinary());

        outline.Split("\n\n").Length.ShouldBe(6);
        outline.ShouldStartWith("1. Ergebnisse Q4 2026\n   Team-Meeting, 12. Januar 2027\n   Notes: Begrüssung, Ziel der Sitzung.\n\n2. Rückblick");
        outline.ShouldContain("   Notes: Zahlen aus dem Monatsbericht nennen.\n   Dank an das Team.");
        outline.ShouldContain("   November | CHF 131'500 | \n");
    }

    [Test]
    public void The_cap_cuts_the_outline_between_two_slides()
    {
        var outline = SlideOutline.Write(SampleDecks.WorstCase());

        var cut = McpResultCap.CutAtParagraph(outline, 2500, out var truncated);

        truncated.ShouldBeTrue();
        outline.ShouldStartWith(cut);
        outline[cut.Length..].ShouldStartWith("\n\n");
        outline[(cut.Length + 2)..].ShouldMatch(@"^\d+\. ");
    }
}

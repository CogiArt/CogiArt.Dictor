// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Mcp;
using Shouldly;

namespace Klacks.Pennino.Tests.Mcp;

/// <summary>
/// The output cut of the reading tools: a body is cut at a paragraph boundary and never inside a surrogate pair.
/// </summary>
[TestFixture]
public class McpTextCutTests
{
    [Test]
    public void A_body_is_cut_at_a_paragraph_boundary()
    {
        var body = "First paragraph.\n\nSecond paragraph that is long.";

        McpTextCut.AtParagraph(body, 25, out var truncated).ShouldBe("First paragraph.");
        truncated.ShouldBeTrue();
        McpTextCut.AtParagraph(body, 1000, out var whole).ShouldBe(body);
        whole.ShouldBeFalse();
    }

    [Test]
    public void A_cut_never_splits_a_surrogate_pair()
    {
        var text = new string('a', 4) + "😀" + "tail";

        McpTextCut.AtParagraph(text, 5, out _).ShouldBe("aaaa");
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Constants;
using Shouldly;

namespace CogiArt.Dictor.Tests.Application;

[TestFixture]
public class DraftExcerptTests
{
    [Test]
    public void Markdown_marks_are_left_out_and_lines_are_joined()
    {
        const string body = "# Kündigung\n\nSehr geehrte Damen, ich **kündige** *jetzt*.\n\n- erster\n| Posten | Betrag |\n|---|---|\n---pagebreak---\n2. zwei";

        DraftExcerpt.From(body).ShouldBe("Kündigung Sehr geehrte Damen, ich kündige jetzt. erster Posten Betrag zwei");
    }

    [Test]
    public void A_long_text_is_cut_at_the_limit_with_an_ellipsis_and_never_inside_a_surrogate_pair()
    {
        var long_ = new string('a', OrderLimits.ExcerptMaxLength - 2) + "😀" + new string('b', 50);

        var excerpt = DraftExcerpt.From(long_)!;

        excerpt.Length.ShouldBeLessThanOrEqualTo(OrderLimits.ExcerptMaxLength);
        excerpt.ShouldEndWith("…");
        excerpt.Any(char.IsSurrogate).ShouldBeFalse();
    }

    [Test]
    public void A_text_without_words_gives_no_excerpt()
    {
        DraftExcerpt.From("\n---pagebreak---\n").ShouldBeNull();
        DraftExcerpt.From(string.Empty).ShouldBeNull();
    }
}

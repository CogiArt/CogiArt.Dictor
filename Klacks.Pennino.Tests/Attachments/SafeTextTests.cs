// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Pennino.Api.Application.Services;
using Shouldly;

namespace Klacks.Pennino.Tests.Attachments;

[TestFixture]
public class SafeTextTests
{
    [Test]
    public void Control_characters_but_tab_and_line_feed_are_removed()
    {
        SafeText.WithoutControlCharacters("a\0b\u0001c\td\ne\u0085f").ShouldBe("abc\td\nef");
    }

    [Test]
    public void A_cut_never_splits_a_surrogate_pair()
    {
        SafeText.Cut("ab\U0001F600cd", 3).ShouldBe("ab");
        SafeText.Cut("ab\U0001F600cd", 4).ShouldBe("ab\U0001F600");
        SafeText.Cut("abc", 10).ShouldBe("abc");
    }
}

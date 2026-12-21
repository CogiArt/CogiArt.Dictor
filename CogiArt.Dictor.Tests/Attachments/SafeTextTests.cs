// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Constants;
using Shouldly;

namespace CogiArt.Dictor.Tests.Attachments;

[TestFixture]
public class SafeTextTests
{
    [Test]
    public void Control_characters_but_tab_and_line_feed_are_removed()
    {
        SafeText.Clean("a\0b\u0001c\td\ne\u0085f").ShouldBe("abc\td\nef");
    }

    [Test]
    public void Invisible_format_characters_are_removed_but_the_zero_width_joiners_stay()
    {
        var hidden = "a\u202Eb\u2066c\u200Bd\uFEFFe\U000E0041\U000E007Ff\u200Dg\u200Ch";

        SafeText.Clean(hidden).ShouldBe("abcde" + "f\u200Dg\u200Ch");
    }

    [Test]
    public void A_lone_surrogate_becomes_the_replacement_character()
    {
        SafeText.Clean("a\uD800b\uDC00c\U0001F600").ShouldBe("a\uFFFDb\uFFFDc\U0001F600");
    }

    [Test]
    public void A_log_value_loses_line_feeds_and_tabs_too()
    {
        SafeText.ForLog("bad\nINFO forged\tline\r").ShouldBe("badINFO forgedline");
    }

    [Test]
    public void A_shown_file_name_is_cut_without_splitting_a_surrogate_pair_and_loses_lone_surrogates()
    {
        var name = new string('a', AttachmentLimits.FileNameMaxLength - 1) + "\U0001F600.txt";

        AttachmentNames.Shown(name).ShouldBe(new string('a', AttachmentLimits.FileNameMaxLength - 1));
        AttachmentNames.Shown("x\uD800\u202E.txt").ShouldBe("x\uFFFD.txt");
    }

    [Test]
    public void A_cut_never_splits_a_surrogate_pair()
    {
        SafeText.Cut("ab\U0001F600cd", 3).ShouldBe("ab");
        SafeText.Cut("ab\U0001F600cd", 4).ShouldBe("ab\U0001F600");
        SafeText.Cut("abc", 10).ShouldBe("abc");
    }
}

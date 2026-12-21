// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Services;
using Shouldly;

namespace CogiArt.Dictor.Tests.Application;

[TestFixture]
public class FilingFileNameTests
{
    private static readonly DateOnly Date = new(2026, 12, 16);

    [TestCase("Kündigung Mietvertrag", "Kündigung-Mietvertrag_2026-12-16.docx")]
    [TestCase("  Offerte: 3/2026 (Entwurf)  ", "Offerte-3-2026-Entwurf_2026-12-16.docx")]
    [TestCase("..\\..\\boot.ini", "boot-ini_2026-12-16.docx")]
    [TestCase("", "Brief_2026-12-16.docx")]
    [TestCase("!!!", "Brief_2026-12-16.docx")]
    public void The_subject_is_cleaned_into_a_safe_file_name(string subject, string expected)
    {
        FilingFileName.Build(subject, Date).ShouldBe(expected);
    }

    [Test]
    public void A_long_subject_is_cut()
    {
        var name = FilingFileName.Build(new string('a', 200), Date);

        name.ShouldBe(new string('a', FilingFileName.MaxSubjectLength) + "_2026-12-16.docx");
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Shouldly;

namespace CogiArt.Dictor.Tests.Architecture;

/// <summary>
/// Only the list of kinds, the reader of the house and the source of what is replaced name street, postal code and phone, nothing takes all kinds at once, and the
/// code that talks to a model knows nothing of the letterhead.
/// </summary>
[TestFixture]
public class AboutMeKindsGuardTests
{
    private const string LlmFolder = "Infrastructure/Llm/";

    [Test]
    public void Only_the_kind_list_and_the_house_reader_name_the_program_only_kinds() =>
        SourceTokenScan.ScanApi(
            ["AboutMeKind.Street", "AboutMeKind.PostalCode", "AboutMeKind.Phone", "AboutMeKind.FirstName", "AboutMeKind.LastName"],
            ["../common/", "Domain/Constants/DictorAboutMe.cs", "Application/Services/OwnerHouseDetails.cs", "Application/Masking/DictorMaskValues.cs"]).ShouldBeEmpty();

    [Test]
    public void No_code_of_Dictor_takes_all_kinds() =>
        SourceTokenScan.ScanApi(
            ["AboutMeKinds.All", "Enum.GetValues<AboutMeKind>", "typeof(AboutMeKind)", "(AboutMeKind)", "AboutMeKinds.Parse"],
            ["../common/"]).ShouldBeEmpty();

    [Test]
    public void The_model_side_knows_nothing_of_the_letterhead()
    {
        var files = RepositoryPaths.OwnApiSourceFiles()
            .Where(path => RepositoryPaths.Relative(path).StartsWith(LlmFolder, StringComparison.Ordinal))
            .ToList();

        files.ShouldNotBeEmpty();
        files.Where(path => File.ReadAllText(path).Contains("Letterhead", StringComparison.Ordinal)).ShouldBeEmpty();
    }
}

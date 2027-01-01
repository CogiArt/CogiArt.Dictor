// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Models;
using CogiArt.Dictor.Api.Domain.Models.Documents;
using CogiArt.Dictor.Api.Infrastructure.Documents;
using CogiArt.Dictor.Tests.Llm;
using Shouldly;

namespace CogiArt.Dictor.Tests.AboutMe;

/// <summary>What the letter takes from the house where the own details are empty.</summary>
[TestFixture]
public class LetterheadFromHouseTests
{
    private static readonly LetterheadDetails House =
        new("Musterweg 1", "8000", "Musterstadt", "Musterland", ["privat: 044 000 00 00", "044 111 11 11"]);

    [Test]
    public void An_empty_sender_gets_signature_street_town_country_and_the_first_number_without_its_label()
    {
        var letter = Build(new OwnerProfile { Signature = "Kim Muster" }, House);

        letter.Sender.ShouldBe("Kim Muster\nMusterweg 1\n8000 Musterstadt\nMusterland\n044 000 00 00");
        letter.Place.ShouldBe("Musterstadt");
        letter.SignatureName.ShouldBe("Kim Muster");
    }

    [Test]
    public void A_first_number_without_a_label_is_printed_as_it_is()
    {
        var letter = Build(new OwnerProfile(), House with { Phones = ["044 111 11 11", "privat: 044 000 00 00"] });

        letter.Sender.ShouldEndWith("\n044 111 11 11");
        letter.Sender.ShouldNotContain("044 000 00 00");
    }

    [Test]
    public void The_own_sender_and_place_stay()
    {
        var letter = Build(new OwnerProfile { Sender = "Own", Place = "Ownplace" }, House);

        letter.Sender.ShouldBe("Own");
        letter.Place.ShouldBe("Ownplace");
    }

    [Test]
    public void The_house_town_fills_an_empty_place_beside_an_own_sender()
    {
        var letter = Build(new OwnerProfile { Sender = "Own" }, House);

        letter.Sender.ShouldBe("Own");
        letter.Place.ShouldBe("Musterstadt");
    }

    [Test]
    public void A_house_without_an_address_leaves_the_sender_empty()
    {
        var letter = Build(new OwnerProfile { Signature = "Kim Muster" }, new LetterheadDetails(null, null, null, null, []));

        letter.Sender.ShouldBeEmpty();
        letter.Place.ShouldBeEmpty();
    }

    [Test]
    public void The_name_of_the_house_signs_while_the_own_signature_is_empty()
    {
        var letter = Build(new OwnerProfile { Signature = " " }, House with { Name = "Kim Muster" });

        letter.SignatureName.ShouldBe("Kim Muster");
        letter.Sender.ShouldStartWith("Kim Muster\nMusterweg 1\n");
    }

    [Test]
    public void The_own_signature_goes_before_the_name_of_the_house()
    {
        var letter = Build(new OwnerProfile { Signature = "K. Muster" }, House with { Name = "Kim Muster" });

        letter.SignatureName.ShouldBe("K. Muster");
        letter.Sender.ShouldStartWith("K. Muster\n");
    }

    [Test]
    public void Without_a_name_at_the_house_an_empty_signature_stays_empty() =>
        Build(new OwnerProfile(), House).SignatureName.ShouldBeEmpty();

    private static LetterContent Build(OwnerProfile profile, LetterheadDetails house)
    {
        var plan = PlanAnswerParser.Parse(PlanAnswers.Letter, "de").Plan!.Draft!;
        return new WordContentBuilder(new MarkdownBlockParser()).Build(plan, profile, house);
    }
}

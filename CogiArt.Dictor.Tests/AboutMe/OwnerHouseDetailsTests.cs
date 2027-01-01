// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Common.Api.AboutMe;
using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Infrastructure.Llm;
using Shouldly;

namespace CogiArt.Dictor.Tests.AboutMe;

/// <summary>
/// The reading of the house (two shapes, fresh, once per scope, nothing after an outage) and the block of the system prompt.
/// </summary>
[TestFixture]
public class OwnerHouseDetailsTests
{
    [Test]
    public async Task The_house_is_asked_fresh_and_once()
    {
        var reader = new MarkerAboutMeReader();
        var house = new OwnerHouseDetails(reader);

        var person = await house.PersonAsync(CancellationToken.None);
        var letterhead = await house.LetterheadAsync(CancellationToken.None);

        reader.Reads.ShouldBe([true]);
        person!.CallName.ShouldBe(MarkerAboutMeReader.Marker(AboutMeKind.CallName));
        letterhead!.Street.ShouldBe(MarkerAboutMeReader.Marker(AboutMeKind.Street));
    }

    [Test]
    public async Task An_outage_gives_nothing_even_when_values_came()
    {
        var house = new OwnerHouseDetails(new MarkerAboutMeReader(unreachable: true));

        (await house.PersonAsync(CancellationToken.None)).ShouldBeNull();
        (await house.LetterheadAsync(CancellationToken.None)).ShouldBeNull();
    }

    [TestCase("Kim", "Muster", "Kim Muster")]
    [TestCase("Kim", null, null)]
    [TestCase(null, "Muster", null)]
    public async Task Only_both_names_together_make_a_name(string? first, string? last, string? expected)
    {
        var values = new Dictionary<AboutMeKind, IReadOnlyList<string>> { [AboutMeKind.CallName] = ["Kimi"] };
        if (first is not null)
        {
            values[AboutMeKind.FirstName] = [first];
        }

        if (last is not null)
        {
            values[AboutMeKind.LastName] = [last];
        }

        var house = new OwnerHouseDetails(new MarkerAboutMeReader { Now = new AboutMeDetails(values, false) });

        (await house.LetterheadAsync(CancellationToken.None))!.Name.ShouldBe(expected);
    }

    [Test]
    public void No_record_of_the_details_shows_a_value_as_text()
    {
        new PersonDetails("marker-a", "informal", "female").ToString().ShouldNotContain("marker-a");
        new LetterheadDetails("marker-b", null, null, null, []).ToString().ShouldNotContain("marker-b");
    }

    [Test]
    public void No_details_give_no_block()
    {
        AboutPersonPrompt.Block(null).ShouldBeEmpty();
        AboutPersonPrompt.Block(new PersonDetails(null, null, null)).ShouldBeEmpty();
    }

    [Test]
    public void An_unstated_writing_form_asks_for_neutral_language()
    {
        var block = AboutPersonPrompt.Block(new PersonDetails(null, AboutMeRules.Formal, null));

        block.ShouldContain(AboutMePrompt.FormalSentence);
        block.ShouldContain(AboutMePrompt.NeutralGenderSentence);
    }

    [Test]
    public void The_block_says_the_call_name_is_for_conversation_and_letters_carry_the_senders_name()
    {
        var block = AboutPersonPrompt.Block(new PersonDetails("Kim", null, null));

        block.ShouldContain("The name to call the person is only for addressing them in conversation");
        block.ShouldContain("Letters are signed with the sender's name from the stored details, which the application prints itself.");
    }

    [Test]
    public void The_block_keeps_form_of_address_and_name_away_from_documents()
    {
        var block = AboutPersonPrompt.Block(new PersonDetails("Kim", AboutMeRules.Informal, "female"));

        block.ShouldContain("only to a question you ask back");
        block.ShouldContain("never changes how a document addresses its recipient");
        block.ShouldContain("never write it into a field, the body, a slide or a cell");
        block.ShouldNotContain(AboutMePrompt.NeutralGenderSentence);
        block.ShouldNotContain("owner", Case.Insensitive);
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using DocumentFormat.OpenXml.Packaging;
using CogiArt.Dictor.Api.Application.Services;
using CogiArt.Dictor.Api.Domain.Models;
using CogiArt.Dictor.Api.Domain.Models.Documents;
using CogiArt.Dictor.Api.Infrastructure.Documents;
using CogiArt.Dictor.Tests.Llm;
using Shouldly;

namespace CogiArt.Dictor.Tests.Documents;

[TestFixture]
public class WordContentBuilderTests
{
    private static readonly OwnerProfile Profile = new()
    {
        Sender = "Klacks Software\nMusterweg 1\n8000 Zürich",
        Place = "Zürich",
        Signature = "Hans Muster",
        Language = "de",
    };

    [Test]
    public void An_offer_prints_the_server_totals_in_swiss_format_and_passes_the_validator()
    {
        var plan = PlanAnswerParser.Parse(PlanAnswers.Offer, "de").Plan!.Draft!;
        var letter = new WordContentBuilder(new MarkdownBlockParser()).Build(plan, Profile);

        var bytes = SampleLetters.Renderer().Render(letter);
        var text = DocumentText(bytes);

        Should.NotThrow(() => new OpenXmlValidationGate().EnsureValid(bytes));
        letter.Sender.ShouldBe(Profile.Sender);
        letter.SignatureName.ShouldBe("Hans Muster");
        letter.Body.OfType<TableBlock>().ShouldHaveSingleItem().Rows.Count.ShouldBe(3);
        text.ShouldContain("3'600.00");
        text.ShouldContain("3'650.00");
        text.ShouldNotContain("9999");
        text.ShouldContain("Gültig bis: ");
        text.ShouldContain("30 Tage netto");
    }

    [Test]
    public void A_note_has_its_title_and_no_address_block_or_signature()
    {
        var plan = PlanAnswerParser.Parse("""{"action":"draft","templateKey":"note","fields":{"title":"Protokoll"},"body":"Text"}""", "de")
            .Plan!.Draft!;

        var letter = new WordContentBuilder(new MarkdownBlockParser()).Build(plan, Profile);

        letter.Subject.ShouldBe("Protokoll");
        letter.Sender.ShouldBeEmpty();
        letter.Recipient.ShouldBeEmpty();
        letter.SignatureName.ShouldBeEmpty();
        Should.NotThrow(() => new OpenXmlValidationGate().EnsureValid(SampleLetters.Renderer().Render(letter)));
    }

    [Test]
    public void An_english_letter_writes_the_english_date()
    {
        var plan = PlanAnswerParser.Parse(
                """{"action":"draft","templateKey":"letter","language":"en","recipientCountry":"GB","fields":{"subject":"S","salutation":"Dear Ms Smith","closing":"Kind regards"},"body":"Text"}""",
                "de")
            .Plan!.Draft!;

        var text = DocumentText(SampleLetters.Renderer().Render(new WordContentBuilder(new MarkdownBlockParser()).Build(plan, Profile)));

        text.ShouldContain("Zürich, 16 December 2026");
    }

    private static string DocumentText(byte[] bytes)
    {
        using var document = WordprocessingDocument.Open(new MemoryStream(bytes), false);
        return document.MainDocumentPart!.Document!.InnerText;
    }
}

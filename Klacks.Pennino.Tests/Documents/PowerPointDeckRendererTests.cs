// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using DocumentFormat.OpenXml.Packaging;
using Klacks.Pennino.Api.Domain.Exceptions;
using Klacks.Pennino.Api.Infrastructure.Documents;
using P = DocumentFormat.OpenXml.Presentation;
using Shouldly;

namespace Klacks.Pennino.Tests.Documents;

/// <summary>
/// The PowerPoint deck: valid Open XML (Office 2019 rules) for a title slide, an ordinary deck and the worst case.
/// </summary>
[TestFixture]
public class PowerPointDeckRendererTests
{
    [Test]
    public void A_title_slide_deck_passes_the_validator()
    {
        var bytes = SampleDecks.Renderer().Render("Ergebnisse Q4 2026", SampleDecks.TitleOnly(), "de");

        Should.NotThrow(() => new OpenXmlValidationGate().EnsureValidPresentation(bytes));
    }

    [Test]
    public void A_damaged_deck_is_refused_by_the_gate()
    {
        var bytes = SampleDecks.Renderer().Render("Ergebnisse Q4 2026", SampleDecks.TitleOnly(), "de");
        using var stream = new MemoryStream();
        stream.Write(bytes);
        using (var document = PresentationDocument.Open(stream, isEditable: true))
        {
            var presentation = document.PresentationPart!.Presentation;
            presentation.InsertAt(new P.SlideSize { Cx = 1, Cy = 1 }, 0);
        }

        Should.Throw<DocumentValidationException>(() => new OpenXmlValidationGate().EnsureValidPresentation(stream.ToArray()));
    }

    [Test]
    public void The_ordinary_and_the_worst_case_deck_pass_the_validator()
    {
        Should.NotThrow(() => SampleDecks.Renderer().Render("Ergebnisse", SampleDecks.Ordinary(), "de"));
        Should.NotThrow(() => SampleDecks.Renderer().Render("Grenzfall", SampleDecks.WorstCase(), "en"));
    }
}

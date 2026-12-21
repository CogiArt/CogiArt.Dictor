// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Domain.Models.Documents;
using CogiArt.Dictor.Api.Infrastructure.Documents;
using Microsoft.Extensions.Options;

namespace CogiArt.Dictor.Tests.Documents;

/// <summary>
/// A sample letter that uses every element of the dialect, and a renderer on a fixed clock (2026-12-16 09:30 local, UTC+1).
/// </summary>
internal static class SampleLetters
{
    internal static readonly DateTimeOffset FixedUtcNow = new(2026, 12, 16, 8, 30, 0, TimeSpan.Zero);
    internal static readonly TimeSpan LocalOffset = TimeSpan.FromHours(1);

    internal const string Body = """
        # Unser Angebot im Überblick

        Wir danken Ihnen für Ihre Anfrage. Gerne offerieren wir Ihnen **verbindlich** die *jährliche* Pflege, die __Bedingungen__ finden
        Sie unten.

        ## Leistungen

        - Rasen mähen von April bis Oktober
        - Hecken **zweimal** schneiden
        - Laub entfernen

        ### Ablauf

        1. Begehung vor Ort
        2. Bestätigung des Angebots
        3. Start im April

        | Leistung | Häufigkeit | Preis CHF |
        |---|:---:|---:|
        | Rasen | 26-mal | 1'560.00 |
        | Hecken | 2-mal | 840.00 |

        ---pagebreak---

        ## Zahlungsbedingungen

        1. Rechnung je Quartal
        2. Zahlbar innert 30 Tagen

        Für Fragen stehen wir Ihnen gerne zur Verfügung.
        """;

    internal static LetterContent Full(IReadOnlyList<DocumentBlock> body) => new()
    {
        Sender = "Muster Gartenbau\nBahnhofstrasse 1\n8001 Zürich",
        Recipient = "Frau\nAnna Beispiel\nSeeweg 12\n8800 Thalwil",
        Subject = "Angebot Gartenpflege 2027",
        Salutation = "Sehr geehrte Frau Beispiel",
        Body = body,
        Closing = "Freundliche Grüsse",
        SignatureName = "Hans Muster",
    };

    internal static LetterContent FullParsed() => Full(new MarkdownBlockParser().Parse(Body));

    internal static WordLetterRenderer Renderer(string place = "Zürich", DateTimeOffset? utcNow = null) =>
        new(
            new FixedTimeProvider(utcNow ?? FixedUtcNow, LocalOffset),
            Options.Create(new LetterSettings { Place = place }),
            new OpenXmlValidationGate());
}

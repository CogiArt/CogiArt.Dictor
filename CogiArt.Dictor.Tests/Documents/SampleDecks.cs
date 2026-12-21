// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using CogiArt.Dictor.Api.Application.Resources;
using CogiArt.Dictor.Api.Domain.Enums;
using CogiArt.Dictor.Api.Infrastructure.Documents;

namespace CogiArt.Dictor.Tests.Documents;

/// <summary>
/// Sample decks for the renderer tests and the checked-in samples: a title slide only, an ordinary deck with every layout and notes,
/// and the worst case at every limit (longest titles, six bullets of the longest length with sub-bullets, two full columns, a full
/// five-column table, notes of the longest length); and a renderer with a fixed clock.
/// </summary>
internal static class SampleDecks
{
    internal static IReadOnlyList<SlidePlan> TitleOnly() =>
        [new SlidePlan(SlideLayout.Title, "Ergebnisse Q4 2026", "Team-Meeting, 12. Januar 2027")];

    internal static IReadOnlyList<SlidePlan> Ordinary() =>
    [
        new(SlideLayout.Title, "Ergebnisse Q4 2026", "Team-Meeting, 12. Januar 2027", Notes: "Begrüssung, Ziel der Sitzung."),
        new(SlideLayout.Section, "Rückblick", "Was im vierten Quartal geschah"),
        new(SlideLayout.Bullets, "Was gut lief",
            Bullets: [new("Umsatz über Plan", 0), new("+8 % gegenüber Q3", 1), new("Zwei neue Kunden", 0)],
            Notes: "Zahlen aus dem Monatsbericht nennen.\nDank an das Team."),
        new(SlideLayout.TwoColumn, "Vorher und nachher",
            Left: new SlideColumn("Vorher", [new("Manuelle Planung", 0), new("Listen in Excel", 0)]),
            Right: new SlideColumn("Nachher", [new("Automatische Vorschläge", 0)])),
        new(SlideLayout.Table, "Kennzahlen",
            Columns: ["Monat", "Umsatz", "Kunden"],
            Rows: [["Oktober", "CHF 120'000", "41"], ["November", "CHF 131'500", null], ["Dezember", "CHF 140'200", "44"]]),
        new(SlideLayout.Closing, "Danke", "Fragen?"),
    ];

    internal static IReadOnlyList<SlidePlan> WorstCase()
    {
        var title = Text("Langer Folientitel mit vielen Wörtern", 80);
        var subtitle = Text("Ein Untertitel der bis an die Grenze geht", 160);
        var bullet = Text("Ein Aufzählungspunkt mit sehr viel Text der umbrechen muss", 160);
        var columnBullet = Text("Ein Spaltenpunkt mit viel Text der umbricht", 120);
        var heading = Text("Eine lange Spaltenüberschrift", 60);
        var cell = Text("Zelle mit vierzig Zeichen Text", 40);
        var notes = Text("Sprechernotiz mit vielen Sätzen und Gedanken.", 800);
        return
        [
            new(SlideLayout.Title, title, subtitle, Notes: notes),
            new(SlideLayout.Section, title, subtitle, Notes: notes),
            new(SlideLayout.Bullets, title,
                Bullets: [new(bullet, 0), new(bullet, 1), new(bullet, 0), new(bullet, 1), new(bullet, 0), new(bullet, 1)],
                Notes: notes),
            new(SlideLayout.TwoColumn, title,
                Left: new SlideColumn(heading, [new(columnBullet, 0), new(columnBullet, 1), new(columnBullet, 0), new(columnBullet, 1), new(columnBullet, 0)]),
                Right: new SlideColumn(heading, [new(columnBullet, 0), new(columnBullet, 0), new(columnBullet, 1), new(columnBullet, 0), new(columnBullet, 1)]),
                Notes: notes),
            new(SlideLayout.Table, title,
                Columns: [cell, cell, cell, cell, cell],
                Rows: Enumerable.Range(0, 6).Select(_ => (IReadOnlyList<string?>)[cell, cell, cell, cell, cell]).ToList(),
                Notes: notes),
            new(SlideLayout.Closing, title, subtitle, Notes: notes),
        ];
    }

    internal static PowerPointDeckRenderer Renderer() =>
        new(new FixedTimeProvider(new DateTimeOffset(2026, 12, 18, 9, 30, 0, TimeSpan.Zero), TimeSpan.FromHours(1)), new OpenXmlValidationGate());

    private static string Text(string phrase, int length)
    {
        var text = phrase;
        while (text.Length < length)
        {
            text += " " + phrase;
        }

        var cut = text[..length];
        return cut.EndsWith(' ') ? cut[..^1] + "." : cut;
    }
}

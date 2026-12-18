// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Pennino.Tests.Llm;

internal static class PlanAnswers
{
    internal const string Letter =
        """{"action":"draft","templateKey":"letter","language":"de","fields":{"recipient":"Vermietung AG\nSeestrasse 5\n8002 Zürich","subject":"Kündigung des Mietvertrags","salutation":"Sehr geehrte Damen und Herren","closing":"Freundliche Grüsse"},"body":"Hiermit kündige ich den Mietvertrag **fristgerecht**.\n\n- Wohnung 3. OG\n- Parkplatz 12"}""";

    internal const string Offer =
        """{"action":"draft","templateKey":"offer","language":"de","fields":{"recipient":"Beispiel AG","subject":"Offerte Beratung","salutation":"Sehr geehrte Frau Muster","closing":"Freundliche Grüsse","positions":[{"description":"Beratungstag","quantity":3,"unit":"Tag","unitPrice":1200,"lineTotal":9999},{"description":"Spesen","quantity":1.5,"unit":"Pauschale","unitPrice":33.335}],"total":1,"validUntil":"31. Januar 2027","paymentTerms":"30 Tage netto"},"body":"Gerne unterbreiten wir Ihnen folgendes Angebot."}""";

    internal const string Ticket =
        """{"action":"draft","templateKey":"markdown","language":"de","fields":{"title":"Login-Seite lädt langsam"},"body":"# Login-Seite lädt langsam\r\n\r\n## Schritte\r\n\r\n1. Seite öffnen\r\n\r\n\r\n"}""";

    internal const string Sheet =
        """{"action":"draft","templateKey":"sheet","language":"de","fields":{"title":"Kostenaufstellung Sommerfest","sheets":[{"name":"Kosten","columns":[{"header":"Posten","type":"text"},{"header":"Anzahl","type":"integer"},{"header":"Betrag","type":"currency","currency":"chf","total":true},{"header":"Fällig","type":"date"},{"header":"Anteil","type":"percent"},{"header":"Bezahlt","type":"boolean"}],"rows":[["Miete",1,800,"2027-06-30",0.3,true],["Essen",40,1400,null,0.5,false],["=1+1",null,600.5,null,null,null]]}]},"body":"ignored"}""";

    internal const string ProductSheet =
        """{"action":"draft","templateKey":"sheet","language":"de","fields":{"title":"Offerte Möbel","sheets":[{"name":"Offerte","columns":[{"header":"Posten","type":"text"},{"header":"Menge","type":"number"},{"header":"Preis","type":"currency","currency":"CHF"},{"header":"Betrag","type":"currency","currency":"CHF","product":["Menge","Preis"],"total":true}],"rows":[["Tisch",3,120.5,999],["Stuhl",2,45,null],["Spesen",1.5,33.335,null],["Gutschrift",-3,0.835,-2.5],["Hinweis",null,null,null]]}]},"body":""}""";

    internal const string Slides =
        """{"action":"draft","templateKey":"slides","language":"de","fields":{"title":"Ergebnisse Q4 2026","subtitle":"Team-Meeting, 12. Januar 2027","slides":[{"layout":"title","title":"Ergebnisse Q4 2026","subtitle":"Team-Meeting","notes":"Begrüssung, Ziel der Sitzung."},{"layout":"section","title":"Rückblick"},{"layout":"bullets","title":"Was gut lief","bullets":[{"text":"Umsatz über Plan","level":0},{"text":"+8 % gegenüber Q3","level":1},"Zwei neue Kunden"],"notes":"Zahlen aus dem Monatsbericht nennen."},{"layout":"twoColumn","title":"Vorher und nachher","left":{"heading":"Vorher","bullets":["Manuelle Planung"]},"right":{"heading":"Nachher","bullets":["Automatische Vorschläge"]}},{"layout":"table","title":"Kennzahlen","columns":["Monat","Umsatz","Kunden"],"rows":[["Oktober","CHF 120'000","41"],["November","CHF 131'500",null]]},{"layout":"closing","title":"Danke","subtitle":"Fragen?"}]},"body":"ignored"}""";

    internal const string Question = """{"action":"question","question":"An wen geht der Brief?"}""";

    internal const string UnknownTemplate = """{"action":"draft","templateKey":"invoice","fields":{},"body":"x"}""";
}

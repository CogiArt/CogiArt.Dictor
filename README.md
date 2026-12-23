# CogiArt.Dictor

Dictor ist ein Schreibassistent. Du sagst ihm in eigenen Worten, was du brauchst, zum Beispiel «Offerte an die Beispiel AG für
drei Beratungstage» oder «Schreib mir ein Ticket: Die Login-Seite lädt langsam». Dictor schreibt daraus einen **Entwurf**: ein
Word-Dokument, eine Excel-Tabelle, eine PowerPoint-Präsentation oder eine Markdown-Datei. Du siehst eine Vorschau, lässt ihn überarbeiten
und gibst ihn frei. Erst dann legt Dictor die Datei ab, und du lädst sie herunter.

Dictor ist das schreibende Gegenstück zu [CogiArt.Auditus](https://github.com/CogiArt/CogiArt.Auditus). Auditus liest und verdichtet,
Dictor schreibt. Beide Apps gibt es auch einzeln.

Lizenz: AGPL-3.0-only (siehe [`LICENSE`](LICENSE)).

## Was Dictor kann

- **Brief, Offerte, Notiz** als Word-Datei mit PDF-Vorschau. Absender, Ort, Datum und Unterschrift kommen aus «Meine Angaben»; die
  Beträge einer Offerte rechnet Dictor selbst.
- **Text** (zum Beispiel ein Ticket) als Markdown-Datei.
- **Tabelle** als Excel-Datei mit PDF-Vorschau, zum Beispiel «Kostenaufstellung Sommerfest: Miete 800, Essen 35 pro Person für 40
  Personen, Getränke 600, Total» oder «Ferientage meiner fünf Leute pro Monat». Das Sprachmodell plant die Tabelle (Spalten mit Typ,
  Zeilen mit Werten), Dictor baut die Datei: fette, fixierte Kopfzeile, Filter, Zahlenformate (Franken, Prozent, Datum) und eine
  Totalzeile, deren Summe Dictor selbst rechnet und als Formel `SUM` mit fertigem Wert einträgt. Auch Beträge wie Menge × Preis
  rechnet Dictor selbst (auf 2 Stellen gerundet, Formel `ROUND` mit fertigem Wert), nie das Modell. Formeln vom Modell gibt es nicht;
  Text, der wie eine Formel aussieht, bleibt Text. Andere Rechnungen (etwa 40 × 35) macht das Modell, Dictor prüft sie nicht.
- **Präsentation** als PowerPoint-Datei (16:9) mit PDF-Vorschau, zum Beispiel «Mach mir fünf Folien für das Team-Meeting:
  Ergebnisse Q4, drei Massnahmen, nächste Schritte, mit Sprechernotizen». Das Sprachmodell liefert nur den Inhalt (Folien mit
  Titel, Aufzählungen, zwei Spalten oder einer kleinen Tabelle, Sprechernotizen), Dictor gestaltet die Folien selbst mit echten
  PowerPoint-Layouts, einer festen Schrift (Calibri) und Farben, und verkleinert die Schrift stufenweise, wenn viel Text auf einer
  Folie steht. Bilder, Logos, Diagramme und Links gibt es nicht. Die Sprechernotizen stehen auf der Entwurfskarte in der Gliederung
  unter der Vorschau.
- **Sprachen der Dokumente:** Deutsch, Englisch, Französisch, Italienisch. Die Sprache richtet sich nach dem Empfänger (ein Brief nach
  England wird englisch, auch wenn du deutsch diktierst), ausser du nennst sie im Auftrag; sonst gilt die Standardsprache aus «Meine
  Angaben». Datum und Beträge folgen dem Land deiner Adresse (Schweiz: «17. Dezember 2026», «3'600.00»). Eine weitere Sprache ist ein
  Eintrag in `DocumentLanguageCatalog.cs` (siehe `docs/api.md`, Abschnitt «Owner details»).
- **Rückfragen**, wenn etwas Wesentliches fehlt, und **Überarbeiten** im gleichen Gespräch.
- **Anhänge** (PDF, Word, Text) als Material für den Entwurf.
- **Diktat:** Das Mikrofon in der Eingabeleiste und im Fenster schreibt das Gesprochene ins Eingabefeld. Du kannst den Text ändern
  und schickst ihn selbst ab; Dictor schreibt nie einfach mit. Die Erkennung macht Klacks.Stt auf deinem PC oder in deinem Netz,
  oder ein Cloud-Modell (OpenAI, Mistral oder Groq), wenn dieser Anbieter unter «KI-Modelle» einen Schlüssel hat.
- **In Ianus: Text an die anderen Apps.** Die Leiste erkennt beim Tippen und Diktieren, für welche App der Text gedacht ist
  (nur Symbol und Farbe wechseln); Enter übergibt ihn, ein Klick auf das Symbol sofort. Bei leerem Feld wechselt der Klick nur die App
  (wenn Ianus das anbietet), auch bei offenem Entwurf. Der Text bleibt, bis die andere App ihn
  angenommen hat; angehängte Dateien gehen nie mit. Text von einer anderen App beginnt in Dictor einen neuen Brief und wird nur
  dann selbst geschickt, wenn er nachweislich von diesem Computer kommt. Im Browser gibt es das nicht.
- **Noch nicht:** Mail-Entwürfe.

## Was Dictor nie tut

- **Dictor versendet nichts.** Keine Mail, keine Nachricht, kein Formular. Es erzeugt nur Entwürfe, und das Versenden machst immer du.
  Ein Test (`NoSendCodeGuardTests`) bricht den Build, sobald Sende-Code oder ein Sende-Paket ins Projekt kommt.
- **Dictor gibt nichts ohne deine Freigabe heraus.** Eine Freigabe gilt genau für die Datei mit der angezeigten Prüfsumme (SHA-256).
  Heruntergeladen wird immer diese gespeicherte Datei, nie eine neu erzeugte.
- **Dictor nimmt sich keine Rechte im Internet.** Es ruft nur das Sprachmodell auf, das du in den Einstellungen wählst, und beim
  Diktieren den eingestellten Sprachdienst. Verbindest du Dictor mit einer anderen App, fragt es dort regelmässig nach den KI-Anbietern;
  deine Texte schickt es dabei nicht. Aufnahmen speichert Dictor nicht.
- **Ein verbundenes KI-Werkzeug gibt nichts frei.** Über die MCP-Schnittstelle (unten) kann ein Werkzeug Entwürfe erstellen, lesen
  und überarbeiten, aber nie freigeben, ablegen, verwerfen, herunterladen, senden oder Einstellungen ändern. Tests
  (`McpCommandAllowListGuardTests`, `McpSchemeIsolationTests`) brechen den Build, wenn der MCP-Code eine andere Funktion erreicht.

## Externe KI-Werkzeuge (MCP)

Ein KI-Werkzeug auf deinem Computer, zum Beispiel Claude Code oder Claude Desktop, kann Dictor über das Model Context Protocol
Entwürfe schreiben lassen. Unter Einstellungen › Externe KI-Werkzeuge erstellst du einen Token (er wird nur einmal angezeigt,
gilt 90 Tage und lässt sich jederzeit widerrufen). Ohne Token ist der Zugang aus. Eine Anweisung des Werkzeugs geht wie dein
eigener Auftrag an das eingerichtete Sprachmodell; was das Werkzeug liest, geht an den Anbieter des Werkzeugs (bei Claude an
Anthropic). Standardmässig (Bereich `own-orders`) sieht ein Token nur die Aufträge, die es selbst angelegt hat; `all-orders` sieht alle. Überarbeiten (`revise_draft`) darf ein Token in beiden Bereichen nur die Aufträge, die es selbst angelegt hat; andere lehnt Dictor mit `foreignOrder` ab. Hast du in einem Entwurf echte Werte für Platzhalter eingesetzt, bekommt ein Werkzeug von diesem Entwurf keinen Inhalt mehr, auch nicht den Titel des Auftrags und spätere Rückfragen (Regel «Namen zuletzt»: echte Werte verlassen Dictor nie über MCP). Ein Token startet höchstens 10 Schreibrunden pro Stunde. Was ein Werkzeug geschrieben hat,
trägt im Auftragsfenster das Zeichen «via <Name> (…abcd)». ChatGPT und claude.ai können sich nicht verbinden, weil Dictor nur
auf diesem Computer läuft. Tokens, Anmeldung, Bremsen und Aufträge kommen seit 2026-12-18 aus dem MCP-Bereich von CogiArt.Common
(Abschnitt 8 der Bibliotheks-README); Dictor liefert die fünf Werkzeuge. Einrichtung: [`docs/mcp-setup.md`](docs/mcp-setup.md);
Vertrag: [`docs/api.md`](docs/api.md).

## Was an das Sprachmodell geht

Texte gehen nur an einen KI-Anbieter, wenn Dictor schreibt oder ein Diktat korrigiert. Die Einstellungen unter «KI-Modelle»
(Anbieter, Modelle, Modell je Aufgabe, Protokoll des Abgleichs) kommen aus CogiArt.Common, wie in Auditus. Beim Schreiben geht dein
Auftrag samt bisherigen Rückfragen, letztem Entwurf und dem Text deiner Anhänge an das Modell der Aufgabe «Dokumente schreiben» (sonst
an das Standardmodell). Beim Diktieren geht der erkannte Text nur an das Modell, das du für «Diktat korrigieren» wählst; ohne gewähltes
Modell wird nicht korrigiert, das Standardmodell springt nie ein. Wählst du ein lokales Modell (zum Beispiel Ollama auf deinem PC),
bleibt alles bei dir; ein Modell ohne Schlüssel in deinem Netz geht auch. Eine Pseudonymisierung gibt es nicht. Schlüssel werden
verschlüsselt gespeichert, nie zurückgegeben und über unverschlüsseltes `http` nur an diesen Computer geschickt. Ohne Modell übernimmt
Dictor deinen Text wörtlich.

Wenn du einen KI-Anbieter neu anlegst, seinen Schlüssel änderst oder seine Adresse umlenkst und deine Anmeldung älter als 15
Minuten ist, fragt Dictor im Dialog noch einmal nach deinem Passwort und macht dann mit deinen Eingaben weiter.

## Stand (Dezember 2026)

Dictor ist früh in der Entwicklung und läuft bisher **nur lokal** auf einem Windows-PC.

| Teil | Stand |
|---|---|
| Server (.NET 10) mit Weboberfläche (Angular) | läuft lokal auf `http://127.0.0.1:5090` |
| Word-Entwürfe mit Vorschau, Überarbeiten, Verwerfen, Freigabe an Prüfsumme, Ablage | fertig, im Browser durchgetestet |
| KI-Modelle (Bereich aus CogiArt.Common: Anbieter, Modelle, Modell je Aufgabe) | angebunden, echter Aufruf erfolgreich |
| Desktop-Hülle (Tauri): schwebender Kreis und Textfenster | erste Version, läuft unter Windows |
| Freier Auftrag (Dictor wählt Vorlage und Format, Rückfragen), Markdown, Offerten | läuft |
| Excel-Tabellen (Vorschau, Freigabe, Ablage) | läuft, echter Aufruf erfolgreich; in Microsoft Excel nicht geprüft |
| PowerPoint-Präsentationen (Vorschau, Gliederung mit Sprechernotizen, Freigabe, Ablage) | läuft, echter Aufruf erfolgreich; in Microsoft PowerPoint nur automatisch geöffnet (ohne Fehler), von Auge nicht geprüft |
| Eingabeleiste per Klick auf den Kreis, auf der gemeinsamen Leiste von CogiArt.Common (Rolle «Schreiben» mit violettem Streifen und Mund-Symbol, Griff, Einklappen, Feld, Mikrofon, Senden, Sprechblase; Büroklammer, Zahnrad und Anmeldehinweise sind Dictors Teil) | Tests grün; Griff ziehen und Einklappen in der Hülle, Diktat mit echtem Mikrofon und das Verhalten von `beforeinput` in WebView2 von Hand nicht geprüft |
| «Neuer Brief» in der Leiste (auch Alt+N), solange ein Entwurf überarbeitet wird; Einklappen der neuen Hülle (Vertrag 2) behält Text und Auftrag und beendet Aufnahme und Vorlesen | Tests grün; in der echten Hülle nicht geprüft |
| Rollen-Erkennung und Textübergabe in der Leiste (Ianus, Vertrag 2; Dienste aus CogiArt.Common) | Tests grün; in einer isolierten Ianus-Kopie geprüft (Übergabe per Enter und Klick, Ablehnung, lange Texte; Gegenseite ein zweites Dictor und eine Attrappe); mit den echten anderen Apps, echtem Mikrofon und echter Tastatur nicht geprüft |
| Gesprächsfenster an der Leiste (Sprechblase; im gemeinsamen Panel-Rahmen von CogiArt.Common, über der Leiste in der unteren Bildschirmhälfte, sonst darunter) | Tests grün, in der Hülle gestartet; Ziehen mit der Maus, mehrere Bildschirme und Download aus dem Panel von Hand nicht geprüft |
| Anhänge | läuft |
| Farbschema und Sprache aus CogiArt.Common (acht Farbschemata, auf dem Server gespeichert) | läuft, Darstellung im Browser nicht geprüft |
| Diktat (CogiArt.Common: Spracheingabe, Namensliste, Mikrofontest) | läuft mit einem Ersatz-Sprachdienst; mit echter Sprache, echtem Mikrofon und in der Hülle nicht geprüft |
| Sprachausgabe (CogiArt.Common: Stimme, Rückfragen im Antwortfenster vorlesen) | Tests grün; mit echter Stimme und hörbar nicht geprüft |
| MCP-Schnittstelle für KI-Werkzeuge (Entwürfe erstellen, lesen, überarbeiten; Tokens in den Einstellungen, MCP-Bereich von CogiArt.Common seit 2026-12-18) | Tests grün, mit rohem HTTP lokal geprüft; mit echtem Claude Code und Claude Desktop nicht geprüft |
| Gemeinsame Anmeldung und Einstellungen aus einer verbundenen App; unter einem «Haus» (Ianus) eine Einstellungsseite für alle Apps. Ohne Verbindung und ohne Haus läuft Dictor allein wie bisher | Tests grün; im echten Ianus nicht geprüft |
| Mail-Entwürfe, Formulare im Browser ausfüllen (per Browser-Erweiterung, nie absenden) | geplant |
| Betrieb auf einem Server, Verbinden eines PCs als Client | geplant |
| Vorbereitung Windows-Installer auf Atrium (eine Datenbank und ein Sprachdienst pro PC für Auditus, Dictor, Ratio): Server als Windows-Dienst, `/health`, Datenordner `Dictor:DataRoot`, Schlüsselring mit Zertifikat, Einstellungen aus dem Geheimnisordner von Atrium, die Hülle erkennt den installierten Dienst am Port | Tests grün; als echter Windows-Dienst nie gestartet, der Installer selbst fehlt (Plan `docs/plans/2026-12-18-windows-installer.md`, Einstellungen in `docs/api.md`) |

Nicht geprüft: die Darstellung in echtem Microsoft Word, Excel und PowerPoint (die Vorschau entsteht mit LibreOffice), Mac und Linux.

## Teile des Projekts

- `CogiArt.Dictor.Api`: der Server. Er hört nur auf dem eigenen Rechner (`127.0.0.1`) und verweigert den Start mit einer anderen
  Adresse oder einer Datenbank, deren Name nicht mit `dictor` beginnt.
- `CogiArt.Dictor.Ui`: die Weboberfläche (Angular). Sie wird in den Server gebaut.
- `CogiArt.Dictor.Shell`: die Desktop-Hülle (Tauri 2). Ein Klick auf den schwebenden Kreis öffnet die Eingabeleiste; die Sprechblase am
  rechten Ende zeigt oder verbirgt das Gesprächsfenster, das an der Leiste hängt (Eingabe bleibt in der Leiste; der Papierkorb beginnt ein neues
  Gespräch und löscht nichts). Das grosse Fenster mit allen Aufträgen öffnet nur noch das Tray-Menü «Alle Aufträge». Alle Fenster laden die
  Seite des Servers.
  Die Seite des Servers bekommt keinen Zugriff auf Funktionen der Hülle.
- `CogiArt.Dictor.Tests`: die Tests, darunter die Wächter-Tests (kein Sende-Code, keine fremden Netzaufrufe, nur LibreOffice als
  Fremdprozess, keine anonymen Schnittstellen ausser der Anmeldung).
- `common/CogiArt.Common`: gemeinsamer Baustein der Klacks-Apps (Git-Submodul, öffentlich: github.com/CogiArt/CogiArt.Common, fest auf
  einen geprüften Stand gesetzt). Dictor übernimmt daraus Farbschema und Sprache der Oberfläche samt Karte in den
  Einstellungen, die gemeinsamen Stile, die KI-Modelle (Anbieter, Modelle, Modell je Aufgabe, Abgleich), die Spracheingabe (Diktat, Namensliste,
  Mikrofontest) und die Sprachausgabe (Stimme). Der Baustein wird in Server und Oberfläche mitgebaut, nie als Paket geladen.
- `docs/`: Entwurf, Pläne, Entscheide, Schnittstellenbeschreibung (`docs/api.md`) und Übergabe (`docs/HANDOFF.md`).

## Starten (Entwicklung, Windows)

Du brauchst:

- **.NET 10 SDK**, **Node.js 24** und **PowerShell 7**.
- **PostgreSQL** auf `localhost:5434` mit einer Datenbank `dictor`. Benutzer und Passwort stehen in
  `CogiArt.Dictor.Api/appsettings.Development.json`. Diese Zugangsdaten gelten nur für die Entwicklung auf dem eigenen
  Rechner; eine echte Installation braucht ein eigenes Datenbank-Konto mit eigenem Passwort.
- **LibreOffice** unter `C:\Program Files\LibreOffice` für die Vorschau.
- Für die Desktop-Hülle zusätzlich **Rust** (stable) und die C++-Werkzeuge von Visual Studio.

Holen mit dem Submodul:

```
git clone --recurse-submodules https://github.com/CogiArt/CogiArt.Dictor.git
```

Bei einem schon vorhandenen Klon ohne Submodul: `git submodule update --init`. Im Ordner `common/CogiArt.Common/CogiArt.Common.Ui`
**nie** `npm ci` oder `npm install` ausführen: die Bibliothek nutzt die Pakete der Oberfläche (`CogiArt.Dictor.Ui/node_modules`); mit
eigenen Paketen hätte die Oberfläche Angular zweimal. Neuen Stand des Bausteins übernehmen:
`git -C common/CogiArt.Common fetch` und `git -C common/CogiArt.Common checkout <commit>`, dann den Submodul-Stand committen.

Dann:

1. `pwsh -File scripts\start-dictor.ps1`: richtet zuerst den Sprachdienst ein (siehe unten), baut dann die Oberfläche, falls sie
   fehlt, startet den Server und wartet, bis er antwortet.
2. Im Browser `http://127.0.0.1:5090` öffnen. Beim ersten Mal legst du ein Passwort fest (mindestens 12 Zeichen). Eine E-Mail zum
   Zurücksetzen gibt es nicht.
3. Unter «Einstellungen» → «KI-Modelle» einen Anbieter mit Schlüssel einschalten und ein Modell als Standard wählen (oder ohne
   Modell arbeiten: dann wird dein Text wörtlich übernommen).
4. Für den schwebenden Kreis: `pwsh -File scripts\start-shell.ps1`.
5. Beenden: Mit der Maus über den Kreis fahren und auf das kleine × oben rechts klicken, oder im Infobereich der Taskleiste beim
   Dictor-Symbol «Beenden» wählen. Beides beendet Dictor ganz: Kreis, Leiste, Textfenster, Server und den Sprachdienst, aber den
   Sprachdienst nur, wenn das Startskript ihn selbst gestartet hat (der von Auditus oder ein anderswo gestarteter läuft weiter).
   Entwürfe liegen in der Datenbank, es geht nichts verloren. Nur wenn Dictor gerade an einem Entwurf schreibt, fragt es einmal
   nach. Ohne Kreis geht es auch mit `pwsh -File scripts\stop-dictor.ps1`.

Startsymbol (einmal einrichten): `pwsh -File scripts\install-shortcuts.ps1` legt für dich einen Eintrag «Dictor» im Startmenü und
ein Symbol auf dem Desktop an. Ein Klick darauf startet alles ohne sichtbares Fenster: Server und Sprachdienst (nur, was noch nicht
läuft), dann den Kreis. Läuft Dictor schon, bleibt es beim vorhandenen Kreis. Was beim Start passiert, steht in
`%LOCALAPPDATA%\CogiArt.Dictor\logs\dictor-launch.log`. Nochmals ausführen schadet nicht; `-Remove` entfernt die beiden Verknüpfungen wieder. Das Skript ist ein
Hilfsmittel für die Entwicklung; der Windows-Installer ersetzt es später.

Sprachdienst beim Start (Skript `scripts\dictor-stt.ps1`, von Start und Stopp mitbenutzt):

- Das Startskript liest `Speech:LocalSttUrl` wie der Server (`appsettings.json`, `appsettings.Development.json`, dann die
  Umgebungsvariable `Speech__LocalSttUrl`). Ist der Wert leer, startet es keinen Sprachdienst. Zeigt er auf einen anderen Rechner,
  startet es nichts und gibt nur einen Hinweis aus.
- Antwortet unter der Adresse schon ein Klacks.Stt auf `/health` (zum Beispiel der Dienst `CogiArtAuditusStt` von Auditus auf
  Port 5095), nutzt Dictor diesen und startet keinen zweiten: ein Sprachdienst pro PC.
- Sonst baut das Skript Klacks.Stt aus `C:\SourceCode\Klacks.Stt` (Parameter `-SttRepo`), nur beim ersten Mal und nach einem
  neuen Commit dort, nach `%LOCALAPPDATA%\CogiArt.Dictor\stt\app-<commit>`. Es startet ihn unsichtbar, nur auf dieser Adresse
  dieses Rechners, ohne Schlüssel. Protokoll: `%LOCALAPPDATA%\CogiArt.Dictor\stt\stt.log`.
- Die Modelle liegen in `C:\KlacksStt\models`, falls es den Ordner gibt, sonst in `%LOCALAPPDATA%\CogiArt.Dictor\stt\models`.
  Fehlt das Erkennungsmodell Parakeet, lädt das Skript es einmal herunter (etwa 466 MB, Klacks.Stt prüft die Prüfsumme) und zeigt
  den Fortschritt. Nach 20 Minuten gibt es auf; der nächste Start versucht es wieder.
- Klappt beim Sprachdienst etwas nicht, startet Dictor trotzdem; bis dahin geht Diktat nur mit einem Cloud-Modell.

Diktat einrichten (Abschnitt `Speech` in `CogiArt.Dictor.Api/appsettings.json`, oder als Umgebungsvariable `Speech__LocalSttUrl`):

- `Speech:LocalSttUrl`: Adresse eines laufenden **Klacks.Stt** (Vorgabe `http://127.0.0.1:5095/`). Auch eine Adresse im eigenen Netz
  und `http` sind erlaubt. `Speech:ApiKey`: sein Schlüssel, falls er einen verlangt. Ist der Wert leer (z. B.
  `Speech__LocalSttUrl=`), läuft Dictor ohne lokalen Sprachdienst: nur Cloud-Modelle, keine Stimme.
- Stimme: Klacks.Stt liest auf Wunsch Dictors neue Rückfragen im Antwortfenster vor (Einstellungen → «Sprache» →
  «Sprachausgabe»); Entwürfe und Dokumente nie. Der Text geht nur an diesen Klacks.Stt.
- Ohne Klacks.Stt: In den Einstellungen unter «Sprache» ein Cloud-Modell wählen. Das geht nur, wenn unter «KI-Modelle» der Anbieter
  OpenAI, Mistral oder Groq einen Schlüssel hat (dieser wird mitbenutzt); DeepSeek bietet keine Erkennung.
- Die KI-Korrektur des erkannten Texts nutzt nur das Modell der Aufgabe «Diktat korrigieren»; ohne gewähltes Modell bleibt der Text
  unkorrigiert.
- In der Hülle gibt Dictor nur das Mikrofon frei, keine anderen Rechte. Hat Windows Desktop-Apps das Mikrofon gesperrt, öffnet
  «Einstellungen» → «Sprache» → «Diktieren in Dictor» die passende Windows-Seite.

Tests: `dotnet test` im Projektordner; für die Oberfläche `npm test` im Ordner `CogiArt.Dictor.Ui`; für die Hülle `cargo test` im
Ordner `CogiArt.Dictor.Shell/src-tauri`.

## Herkunft

Der Unterbau stammt aus CogiArt.Auditus (Mediator, Anmeldung, Anbindung der Sprachmodelle). Stile, Farbschema und Sprache der
Oberfläche kommen seit dem 17.12.2026 aus CogiArt.Common (dem gemeinsamen Baustein, ebenfalls aus Auditus hervorgegangen). Was kopiert und angepasst wurde,
steht in [`docs/auditus-divergences.md`](docs/auditus-divergences.md). Fremde Bibliotheken behalten ihre eigenen Lizenzen
(DocumentFormat.OpenXml: MIT; pdf.js: Apache-2.0; Tauri: MIT/Apache-2.0).

# CogiArt.Dictor

Dictor ist ein Schreibassistent. Du sagst ihm in eigenen Worten, was du brauchst, zum Beispiel «Offerte an die Beispiel AG für
drei Beratungstage» oder «Schreib mir ein Ticket: Die Login-Seite lädt langsam». Dictor schreibt daraus einen **Entwurf**: ein
Word-Dokument, eine Excel-Tabelle, eine PowerPoint-Präsentation oder eine Markdown-Datei. Du siehst eine Vorschau, lässt ihn überarbeiten
und gibst ihn frei. Erst dann legt Dictor die Datei ab, und du lädst sie herunter.

Dictor ist das schreibende Gegenstück zu [CogiArt.Auditus](https://github.com/CogiArt/CogiArt.Auditus). Auditus liest und verdichtet,
Dictor schreibt. Beide Apps gibt es auch einzeln.

Lizenz: AGPL-3.0-only (siehe [`LICENSE`](LICENSE)).

## Was Dictor kann

- **Brief, Offerte, Notiz** als Word-Datei mit PDF-Vorschau. Absender, Ort, Datum und Unterschrift kommen aus «Meine Angaben» (einen leeren
  Absender und Ort und eine leere Unterschrift füllt Dictor aus «Über mich» einer verbundenen App, siehe «Was an das Sprachmodell geht»); die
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
  Diktieren den eingestellten Sprachdienst. Verbindest du Dictor mit einer anderen App, fragt es dort regelmässig nach den KI-Anbietern
  und beim Schreiben nach deinen Angaben «Über mich»; deine Texte schickt es dabei nicht. Aufnahmen speichert Dictor nicht.
- **Ein verbundenes KI-Werkzeug gibt nichts frei.** Über die MCP-Schnittstelle (unten) kann ein Werkzeug Entwürfe erstellen, lesen
  und überarbeiten, aber nie freigeben, ablegen, verwerfen, herunterladen, senden oder Einstellungen ändern. Tests
  (`McpCommandAllowListGuardTests`, `McpSchemeIsolationTests`) brechen den Build, wenn der MCP-Code eine andere Funktion erreicht.

## Externe KI-Werkzeuge (MCP)

Ein KI-Werkzeug auf deinem Computer, zum Beispiel Claude Code oder Claude Desktop, kann Dictor über das Model Context Protocol
Entwürfe schreiben lassen. Unter Einstellungen › «Externe KI-Werkzeuge (MCP)» klappst du die Zeile «Für Fachleute: andere
KI-Werkzeuge verbinden» auf und erstellst dort einen Token (Adresse für das Werkzeug, auch für CogiArt.Ratio:
`http://127.0.0.1:5090/mcp`; der Token wird nur einmal angezeigt,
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
bleibt alles bei dir; ein Modell ohne Schlüssel in deinem Netz geht auch. Bei einem Modell in der Cloud ersetzt Dictor Namen und Adressen, die es
kennt, vor dem Senden durch Kürzel und setzt sie in der Antwort wieder ein; ein neuer Empfänger, der nur im Auftrag steht, geht lesbar mit. Schlüssel werden
verschlüsselt gespeichert, nie zurückgegeben und über unverschlüsseltes `http` nur an diesen Computer geschickt. Ohne Modell übernimmt
Dictor deinen Text wörtlich.

Führt eine verbundene App unter «Über mich» Angaben für Dictor, gehen beim Schreiben ausserdem Rufname, Ansprache (vertraut oder förmlich)
und Geschlecht an das gewählte Modell, soweit angegeben. Vorname, Nachname, Strasse, Postleitzahl, Wohnort, Land und Telefon gibt Dictor nicht von sich aus an ein Modell:
Dictor setzt sie nur ins Dokument (Absender von Brief und Offerte, wenn dein eigener leer ist; Vorname und Nachname als Unterschrift, wenn deine eigene leer ist und beide dort stehen; der Wohnort in die Datumszeile, wenn
dein Ort leer ist; vom Telefon nur die erste Nummer, ohne ihre Bezeichnung). Stehen diese Angaben in einem Auftrag, auch in einem von Ratio,
oder in einem Dokument, das du anhängst, gehen sie mit dem übrigen Text an das Modell, in die Cloud als Kürzel. In fertigen Dokumenten bleiben sie stehen. Ist die verbundene
App nicht erreichbar, schreibt Dictor nichts aus «Über mich» ins Dokument; hat sie seit dem Start von Dictor noch nie geantwortet, schickt
Dictor nichts an ein Modell in der Cloud.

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

Alle Befehle laufen in **PowerShell 7** (`pwsh`), nicht in der in Windows eingebauten «Windows PowerShell» 5.1.

### Du brauchst

- **Windows** mit **PowerShell 7** (`winget install Microsoft.PowerShell`) und [Git](https://git-scm.com/download/win).
- [**.NET 10 SDK**](https://dotnet.microsoft.com/download/dotnet/10.0).
- [**Node.js 24**](https://nodejs.org) (ab 24.15.0; 22 geht ab 22.22.3). `node --version` zeigt, welches zuerst im Suchpfad liegt;
  ein anderes lehnt das Startskript ab, bevor es etwas installiert.
- [**PostgreSQL**](https://www.postgresql.org/download/windows/) auf diesem PC (geprüft mit 18 und 19), siehe den nächsten Abschnitt.
- Freiwillig: [**LibreOffice**](https://www.libreoffice.org/download/download-libreoffice/) unter `C:\Program Files\LibreOffice` für
  die Vorschau. Ohne LibreOffice gehen Entwurf, Freigabe und Herunterladen trotzdem.
- Freiwillig, nur für den schwebenden Kreis: [**Rust**](https://rustup.rs) (stable) und die C++-Werkzeuge von Visual Studio
  («Desktopentwicklung mit C++»).

### PostgreSQL einrichten

Dictor erwartet die Datenbank auf `localhost`, **Port 5434**, Benutzer `postgres`, Passwort `admin`
(`CogiArt.Dictor.Api/appsettings.Development.json`). Im Installationsprogramm also als Port 5434 statt des vorgeschlagenen 5432 und
als Passwort `admin` eingeben. Diese Zugangsdaten gelten nur für die Entwicklung auf dem eigenen Rechner; eine echte Installation
braucht ein eigenes Datenbank-Konto mit eigenem Passwort. Die Datenbank `dictor` legt Dictor beim ersten Start selbst an; dabei
steht im Protokoll einmal eine Zeile `fail: … database 'dictor'`, das ist normal.

Läuft dein PostgreSQL mit anderem Port oder Passwort, oder soll die Datenbank anders heissen (der Name muss mit `dictor` beginnen),
gib das vor dem Start im selben Fenster an:

```powershell
$env:ConnectionStrings__Default = 'Host=localhost;Port=5432;Database=dictor;Username=postgres;Password=DEIN-PASSWORT'
```

Nicht als dauerhafte Windows-Umgebungsvariable setzen: andere CogiArt-Apps lesen denselben Namen und bekämen die falsche
Datenbank.

### Holen und starten

1. Holen, mit dem Submodul:

   ```powershell
   git clone --recurse-submodules https://github.com/CogiArt/CogiArt.Dictor.git
   cd CogiArt.Dictor
   ```

   Bei einem Klon ohne Submodul (Ordner `common/CogiArt.Common` leer): `git submodule update --init --recursive`.
2. Wenn Dictor keinen Sprachdienst einrichten soll (das Mikrofon ist freiwillig), vorher im selben Fenster
   `$env:Speech__LocalSttUrl = ' '` eingeben. Sonst siehe «Sprachdienst beim Start» unten: dort steht auch, wann Sprachmodelle
   (zusammen etwa 616 MB) geladen werden – nie ohne deine Zustimmung.
3. `pwsh -File scripts\start-dictor.ps1`: richtet zuerst den Sprachdienst ein, baut dann die Oberfläche, falls sie fehlt, startet den
   Server und wartet, bis er antwortet. Beim ersten Bauen erscheinen viele Warnungen; entscheidend ist die letzte Zeile (`Dictor runs
   on …` oder ein Satz, was fehlt). Scheitert der Start an der Datenbank, sagt das Skript, woran (nicht erreichbar, Anmeldung
   abgewiesen, falscher Port) und wo das Protokoll liegt.
4. Im Browser `http://127.0.0.1:5090` öffnen. Beim ersten Mal legst du ein Passwort fest (mindestens 12 Zeichen). Eine E-Mail zum
   Zurücksetzen gibt es nicht.
5. Unter «Einstellungen» → «KI-Modelle» einen Anbieter mit Schlüssel einschalten und ein Modell als Standard wählen (oder ohne
   Modell arbeiten: dann wird dein Text wörtlich übernommen). Absender, Ort und Unterschrift für Briefe trägst du unter «Profil» →
   «Meine Angaben» ein.
6. Freiwillig, für den schwebenden Kreis (braucht Rust und die C++-Werkzeuge): `pwsh -File scripts\start-shell.ps1`.
7. Beenden: `pwsh -File scripts\stop-dictor.ps1`. Mit dem Kreis auch: mit der Maus darüber fahren und auf das kleine × oben rechts
   klicken, oder im Infobereich der Taskleiste beim Dictor-Symbol «Beenden» wählen. Beendet wird Dictor ganz, der Sprachdienst aber
   nur, wenn das Startskript ihn selbst gestartet hat (der von Auditus oder ein anderswo gestarteter läuft weiter). Entwürfe liegen
   in der Datenbank, es geht nichts verloren. Nur wenn Dictor gerade an einem Entwurf schreibt, fragt der Kreis einmal nach.

`pwsh -File scripts\start-dictor.ps1 -RebuildUi` baut die Oberfläche neu, zum Beispiel nach einem Update. Nach einem Wechsel der
Node.js-Version installieren die Startskripte beim nächsten Bauen die Pakete neu, wenn sie sie selbst installiert haben. Einen Ordner
`node_modules`, den du selbst (oder ein älteres Startskript) angelegt hast, rühren sie nicht an: dann von Hand löschen. Dasselbe gilt,
wenn ein Update neue Pakete mitbringt. Die Meldung `npm audit` beim Installieren verlangt für den Start nichts von dir.

Das Protokoll steht in `dictor-api.log`, Fehlermeldungen des Starts in `dictor-api.log.err`.

Im Ordner `common/CogiArt.Common/CogiArt.Common.Ui` **nie** `npm ci` oder `npm install` ausführen: die Bibliothek nutzt die Pakete der
Oberfläche (`CogiArt.Dictor.Ui/node_modules`); mit eigenen Paketen hätte die Oberfläche Angular zweimal. Neuen Stand des Bausteins
übernehmen: `git -C common/CogiArt.Common fetch` und `git -C common/CogiArt.Common checkout <commit>`, dann den Submodul-Stand
committen.

### Passwort vergessen

Dictor beenden, dann im Ordner `CogiArt.Dictor`

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project CogiArt.Dictor.Api --no-launch-profile -- --reset-owner            # erklärt nur, was passiert
dotnet run --project CogiArt.Dictor.Api --no-launch-profile -- --reset-owner --confirm  # setzt die Anmeldung zurück
```

und Dictor neu starten; danach legst du das Passwort neu fest.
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
- Sonst baut das Skript Klacks.Stt aus dem Quellcode, den es **im Ordner neben Dictor** sucht (liegt Dictor in `…\CogiArt.Dictor`,
  dann in `…\Klacks.Stt`; ein anderer Ort mit `-SttRepo <Ordner>`). Holen, im selben übergeordneten Ordner:
  `git clone --branch v1.3.2 https://github.com/HeribertG/Klacks.Stt.git` (ein vorhandener Klon: `git fetch --tags`, dann
  `git checkout v1.3.2`). Fehlt er, warnt das Skript und Dictor startet ohne. Gebaut wird nur beim
  ersten Mal und nach einem neuen Commit dort, nach `%LOCALAPPDATA%\CogiArt.Dictor\stt\app-<commit>`. Der Dienst startet unsichtbar,
  nur auf dieser Adresse dieses Rechners, ohne Schlüssel. Protokoll: `%LOCALAPPDATA%\CogiArt.Dictor\stt\stt.log`.
- Die Modelle liegen in `C:\KlacksStt\models`, falls es den Ordner gibt, sonst in `%LOCALAPPDATA%\CogiArt.Dictor\stt\models`.
  Fehlen die Modelle (Erkennung Parakeet, Autor NVIDIA, Lizenz CC BY 4.0, etwa 488 MB, von
  <https://github.com/HeribertG/Klacks.Stt/releases/tag/speech-model-parakeet-tdt-0.6b-v3-int8-r1>; Stimme Supertonic etwa
  129 MB von `github.com/k2-fsa/sherpa-onnx`; Klacks.Stt ab 1.3.2 prüft die Prüfsumme), **fragt** das Skript mit Grösse und Quelle. Wo niemand antworten kann (Dienst, CI, Start über das
  Symbol), ist der Schalter die Zustimmung: `pwsh -File scripts\start-dictor.ps1 -DownloadSpeechModel`. Die eine Frage nennt alle fehlenden Modelle und ihre Gesamtgrösse; `-DownloadSpeechModel` gilt für alle. Nach dem Ja lädt das Skript
  genau die genannten Modelle (auch in den Dienst einer anderen App) und zeigt den Fortschritt (je Modell gibt es nach 20 Minuten
  auf). Der Server lädt von sich aus kein Modell (`Speech:AutoInstallModels` ist aus): Ohne Zustimmung bleiben die fehlenden Modelle
  liegen, die Einstellungen unter «Sprache» nennen sie mit Grösse und Quelle und laden sie auf Knopfdruck.- Klappt beim Sprachdienst etwas nicht, startet Dictor trotzdem; bis dahin geht Diktat nur mit einem Cloud-Modell.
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

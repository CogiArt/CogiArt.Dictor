# Klacks.Pennino

Pennino ist ein Schreibassistent. Du sagst ihm in eigenen Worten, was du brauchst, zum Beispiel «Offerte an die Beispiel AG für
drei Beratungstage» oder «Schreib mir ein Ticket: Die Login-Seite lädt langsam». Pennino schreibt daraus einen **Entwurf**: ein
Word-Dokument, eine Markdown-Datei und später auch Excel und PowerPoint. Du siehst eine Vorschau, lässt ihn überarbeiten und gibst
ihn frei. Erst dann legt Pennino die Datei ab, und du lädst sie herunter.

Pennino ist das schreibende Gegenstück zu [Klacks.Distill](https://github.com/HeribertG/Klacks.Distill). Distill liest und verdichtet,
Pennino schreibt. Beide Apps gibt es auch einzeln.

Lizenz: AGPL-3.0-only (siehe [`LICENSE`](LICENSE)).

## Was Pennino nie tut

- **Pennino versendet nichts.** Keine Mail, keine Nachricht, kein Formular. Es erzeugt nur Entwürfe, und das Versenden machst immer du.
  Ein Test (`NoSendCodeGuardTests`) bricht den Build, sobald Sende-Code oder ein Sende-Paket ins Projekt kommt.
- **Pennino gibt nichts ohne deine Freigabe heraus.** Eine Freigabe gilt genau für die Datei mit der angezeigten Prüfsumme (SHA-256).
  Heruntergeladen wird immer diese gespeicherte Datei, nie eine neu erzeugte.
- **Pennino nimmt sich keine Rechte im Internet.** Es ruft nur das Sprachmodell auf, das du in den Einstellungen wählst.

## Was an das Sprachmodell geht

Dein Auftrag geht im Klartext an das Sprachmodell, das du in den Einstellungen gewählt hast (zum Beispiel DeepSeek oder OpenAI).
Später kommen auch der Text deiner Anhänge und deine Rückfragen dazu. Wählst du ein lokales Modell (zum Beispiel Ollama auf deinem PC),
bleibt alles bei dir. Eine Pseudonymisierung gibt es noch nicht. Der Schlüssel des Anbieters wird verschlüsselt gespeichert und nie
zurückgegeben. Ohne Sprachmodell übernimmt Pennino deinen Text wörtlich.

## Stand (Dezember 2026)

Pennino ist früh in der Entwicklung und läuft bisher **nur lokal** auf einem Windows-PC.

| Teil | Stand |
|---|---|
| Server (.NET 10) mit Weboberfläche (Angular) | läuft lokal auf `http://127.0.0.1:5090` |
| Word-Entwürfe mit Vorschau, Überarbeiten, Verwerfen, Freigabe an Prüfsumme, Ablage | fertig, im Browser durchgetestet |
| Sprachmodell (DeepSeek, OpenAI, lokal) | angebunden, echter Aufruf erfolgreich |
| Desktop-Hülle (Tauri): schwebender Kreis und Textfenster | erste Version, läuft unter Windows |
| Freier Auftrag (Pennino wählt Vorlage und Format, Rückfragen), Markdown, Offerten | in Arbeit |
| Eingabeleiste per Klick auf den Kreis (wie Distills Assistentenleiste) | läuft |
| Diktat, Anhänge | geplant |
| Excel, PowerPoint, Mail-Entwürfe, Formulare im Browser ausfüllen (per Browser-Erweiterung, nie absenden) | geplant |
| Betrieb auf einem Server, Verbinden eines PCs als Client | geplant |

Nicht geprüft: die Darstellung in echtem Microsoft Word (die Vorschau entsteht mit LibreOffice), Mac und Linux.

## Teile des Projekts

- `Klacks.Pennino.Api`: der Server. Er hört nur auf dem eigenen Rechner (`127.0.0.1`) und verweigert den Start mit einer anderen
  Adresse oder einer Datenbank, deren Name nicht mit `pennino` beginnt.
- `Klacks.Pennino.Ui`: die Weboberfläche (Angular). Sie wird in den Server gebaut.
- `Klacks.Pennino.Shell`: die Desktop-Hülle (Tauri 2). Ein Klick auf den schwebenden Kreis öffnet die Eingabeleiste; das Antwortfenster darüber lädt die Seite des Servers.
  Die Seite des Servers bekommt keinen Zugriff auf Funktionen der Hülle.
- `Klacks.Pennino.Tests`: die Tests, darunter die Wächter-Tests (kein Sende-Code, keine fremden Netzaufrufe, nur LibreOffice als
  Fremdprozess, keine anonymen Schnittstellen ausser der Anmeldung).
- `docs/`: Entwurf, Pläne, Entscheide, Schnittstellenbeschreibung (`docs/api.md`) und Übergabe (`docs/HANDOFF.md`).

## Starten (Entwicklung, Windows)

Du brauchst:

- **.NET 10 SDK**, **Node.js 24** und **PowerShell 7**.
- **PostgreSQL** auf `localhost:5434` mit einer Datenbank `pennino`. Benutzer und Passwort stehen in
  `Klacks.Pennino.Api/appsettings.Development.json`. Diese Zugangsdaten gelten nur für die Entwicklung auf dem eigenen
  Rechner; eine echte Installation braucht ein eigenes Datenbank-Konto mit eigenem Passwort.
- **LibreOffice** unter `C:\Program Files\LibreOffice` für die Vorschau.
- Für die Desktop-Hülle zusätzlich **Rust** (stable) und die C++-Werkzeuge von Visual Studio.

Dann:

1. `pwsh -File scripts\start-pennino.ps1`: baut die Oberfläche, falls sie fehlt, startet den Server und wartet, bis er antwortet.
2. Im Browser `http://127.0.0.1:5090` öffnen. Beim ersten Mal legst du ein Passwort fest (mindestens 12 Zeichen). Eine E-Mail zum
   Zurücksetzen gibt es nicht.
3. Unter «Einstellungen» ein Sprachmodell eintragen (oder ohne Modell arbeiten: dann wird dein Text wörtlich übernommen).
4. Für den schwebenden Kreis: `pwsh -File scripts\start-shell.ps1`. Beenden über das Symbol im Infobereich der Taskleiste.
5. Anhalten mit `pwsh -File scripts\stop-pennino.ps1`.

Tests: `dotnet test` im Projektordner; für die Oberfläche `npm test` im Ordner `Klacks.Pennino.Ui`; für die Hülle `cargo test` im
Ordner `Klacks.Pennino.Shell/src-tauri`.

## Herkunft

Der Unterbau stammt aus Klacks.Distill (Mediator, Anmeldung, Anbindung der Sprachmodelle, Stile). Was kopiert und angepasst wurde,
steht in [`docs/distill-divergences.md`](docs/distill-divergences.md). Fremde Bibliotheken behalten ihre eigenen Lizenzen
(DocumentFormat.OpenXml: MIT; pdf.js: Apache-2.0; Tauri: MIT/Apache-2.0).

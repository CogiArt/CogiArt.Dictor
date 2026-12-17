# Footer and legal pages: plan (2026-12-17)

Owner (2026-12-17): the web window lacks the footer with Impressum, Datenschutz and Quellcode (AGPL-3.0) that Distill has. Pennino
is not part of Klacks.Common, so this is Pennino work. Model: Distill's `presentation/surface/footer`, `presentation/legal/{imprint,
privacy,licence,third-party-licences}` and the links under the login form (read-only in `C:\SourceCode\Klacks.Distill`).

## What to build

- Footer on every page of the settings/web window (not in the compact `/w` and not in `/bar`), and the three links under the
  login and setup form: **Impressum | Datenschutz | Quellcode (AGPL-3.0)**, plus a licence page with the full AGPL text link and
  the third-party licences (generated list like Distill's, or a static list of the direct packages with their licence).
- Routes are public (reachable without sign-in), like Distill. Texts i18n de/en; keys `footer.*`, `imprint.*`, `privacy.*`,
  `licence.*`.
- Source link: `https://github.com/HeribertG/Klacks.Pennino` (public since 2026-12-17). The licence page names the running
  version (from the API version endpoint if one exists, otherwise the build's package version).
- Imprint: same publisher block as Distill (Klacks Software, Heribert Gasparoli, sole proprietorship, no commercial register entry,
  no UID: never claim GmbH or a UID). Take the text from Distill's `imprint.*` keys unchanged except the product name.

## Privacy text for Pennino (draft; the implementer must check every sentence against the code and correct it)

> **Update 2026-12-17 (MCP):** the privacy page has a new section 6 "Externe KI-Werkzeuge (MCP)" (keys `privacy.mcp-*`); the
> sections after it are now 7 to 11, and `privacy.never-text`, `privacy.outside-text`, `privacy.intro` and the retention list name
> the connected tool and the kept key rows. Contract: `docs/api.md`, section "External AI tools (MCP)".

1. **Verantwortlich:** wer diese Pennino-Instanz betreibt; Pennino läuft auf dem eigenen Computer, Daten gehen nicht an den
   Herausgeber der Software.
2. **Wo die Daten liegen:** eigene PostgreSQL-Datenbank auf dem Rechner des Betreibers (Aufträge, Gesprächsrunden, Entwürfe,
   Ablage, Einstellungen, „Meine Angaben“); erzeugte Dateien und Anhänge im Ordner `%LOCALAPPDATA%\Klacks.Pennino\files`; der
   Schlüssel des KI-Anbieters verschlüsselt (Windows-Datenschutz-API), nie angezeigt.
3. **Was Pennino nie tut:** sendet nie etwas in deinem Namen, keine Mail, keine Nachricht, kein Formular; es erstellt nur Entwürfe,
   die du selbst herunterlädst oder ablegst.
4. **Was an den KI-Anbieter geht:** der Auftragstext, die Rückfragen und Antworten der Runde, bei einer Überarbeitung der letzte
   Entwurf, bei Anhängen deren ausgelesener Text; **nicht** „Meine Angaben“ (Absender, Ort, Unterschrift), die setzt Pennino selbst
   ein. Ohne eingerichteten Anbieter geht nichts nach aussen; der Text wird wörtlich übernommen. Welcher Anbieter das ist, bestimmt
   der Inhaber in den Einstellungen; ein lokales Modell ist möglich.
5. **Weitere Verbindungen nach aussen:** keine (check: only the model HttpClient exists; LibreOffice runs locally without network).
6. **Cookies und Speicher:** ein Anmelde-Cookie `pennino_session` (nur eine zufällige Kennung, für Skripte nicht lesbar); keine
   Tracking- oder Werbe-Cookies; im Browser-Speicher nur Einstellungen dieses Geräts (Sprache, Farbschema …; check what is stored).
   Die Desktop-Hülle speichert Position von Kreis und Leiste in einer Datei im Benutzerprofil.
7. **Wie lange Daten bleiben:** check the code for every retention rule (sessions idle/absolute limit; discarded drafts and their
   files after the security fix; anything else). Say plainly where nothing is deleted automatically.
8. **Fragen und Auskunft:** an den Betreiber (Kontakt: Impressum).
9. **Änderungen:** beschreibt die laufende Version.

## Tests

Footer visible on settings pages and absent on `/w` and `/bar`; legal routes reachable signed out; i18n catalogue guard green;
links have stable ids like Distill (`footer-imprint-link` …). No new backend endpoint unless the version is needed.

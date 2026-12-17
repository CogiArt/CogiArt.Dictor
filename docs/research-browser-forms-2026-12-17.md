# Pennino: Formulare im Browser ausfüllen (Recherche 2026-12-17)

Stand: reine Web-Recherche, nichts installiert oder ausprobiert. "Vermutung" markiert Unbelegtes.

## 1. Playwright im bereits offenen, angemeldeten Chrome/Edge?

**Kurz: Nein, nicht mit dem normalen Alltags-Browser.**

- `connectOverCDP` braucht einen Browser, der mit `--remote-debugging-port` gestartet wurde. Die Playwright-Doku nennt die Verbindung "significantly lower fidelity" als das Playwright-Protokoll, nur für Chromium-Browser.
- **Chrome 136+:** `--remote-debugging-port` und `--remote-debugging-pipe` werden für das **Standard-Profil nicht mehr beachtet**. Sie wirken nur zusammen mit `--user-data-dir` auf einem **nicht standardmässigen** Verzeichnis. Grund laut Chrome: Infostealer haben über den Debug-Port Cookies aus dem Standardprofil gestohlen; ein anderes Verzeichnis nutzt einen anderen Verschlüsselungsschlüssel. Chrome empfiehlt für Automatisierung "Chrome for Testing".
- **Folge:** Ein Alltags-Chrome lässt sich nicht nachträglich "debug-fähig" machen. Wer ihn mit eigenem `--user-data-dir` startet, hat ein **leeres Profil ohne bestehende Logins**.
- `launchPersistentContext` mit dem echten Profil: Die Playwright-Doku sagt, Browser erlauben **nicht mehrere Instanzen mit demselben User-Data-Verzeichnis** (Profil-Sperre), und das Automatisieren des Standard-Chrome-Profils sei wegen der Chrome-Richtlinie "not supported"; Seiten laden evtl. nicht oder der Browser beendet sich. Empfohlen: ein eigenes, separates Verzeichnis. Also: eigenes Fenster, keine bestehenden Logins (man meldet sich einmal im Automations-Profil an, das bleibt dann gespeichert).
- **Neuere Wege (Chrome 144+):** Chrome kann unter `chrome://inspect/#remote-debugging` Debug-Verbindungen zulassen; bei jeder Verbindung erscheint ein Bestätigungsdialog und ein Banner "Chrome is being controlled by automated test software" (Quelle: Chrome-DevTools-MCP-Blog). Das ist für Chrome DevTools MCP gedacht; ob Playwright .NET sich so an das Alltagsprofil hängen kann, ist **nicht belegt** (Vermutung: nicht ohne Weiteres).
- **Playwright MCP Bridge** (Erweiterung für Chrome/Edge) hängt sich an bestehende Tabs und nutzt Logins und Cookies. Das ist aber eine Erweiterung plus Node-Server (`npx @playwright/mcp --extension`), also faktisch Variante 3.
- **Edge:** Die Einschränkung ist nur für Chrome belegt. Für Edge fand ich keine bestätigende Quelle (Vermutung: ähnlich, da Chromium).

## 2. Playwright für .NET

- NuGet `Microsoft.Playwright` 1.66.0 (Dez 2026), .NET Standard 2.0 (läuft mit .NET 10). Das nupkg ist ca. **230 MB** (enthält den Node-Treiber).
- Browser-Download per `playwright install`: laut Doku "a few hundred megabytes" (macOS-Beispiel: Chromium ca. 281 MB). Ablage unter `%USERPROFILE%\AppData\Local\ms-playwright`.
- **Lizenz:** Die NuGet-Seite und das Repo `playwright-dotnet` nennen **MIT** (Copyright Darío Kondratiuk); der Playwright-Kern (`microsoft/playwright`) ist **Apache-2.0**. Beides mit AGPL-3.0 verträglich.
- **Windows ARM64 (relevant: PC 1 ist ARM64):** Die offizielle .NET-Systemanforderung nennt ARM64 nur für Debian/Ubuntu. Im Playwright-Quelltext (`registry/index.ts`) fand ich für Chromium **keinen Windows-ARM64-Eintrag**, nur `win64` (x64); der Download würde dort mit "does not support chromium on <plattform>" abbrechen. Das ist eine Lesart des Quelltexts, **nicht praktisch getestet**. Möglicher Ausweg (Vermutung): `Channel = "msedge"` bzw. `"chrome"` mit dem installierten Browser nutzen, statt Chromium herunterzuladen. Vor jeder Entscheidung auf dem Surface-Gerät testen.

## 3. Alternative: Browser-Erweiterung (Manifest V3)

Aufbau: Content-Script liest/füllt die Felder; Service-Worker spricht mit dem Desktop-Client per **Native Messaging** (Permission `nativeMessaging`, Host-Manifest, Windows-Registry-Eintrag, `allowed_origins` ohne Wildcards, Chrome startet den Host als Prozess über stdin/stdout, Nachrichten Host-zu-Chrome max. 1 MB) oder per Localhost-Verbindung. Content-Scripts selbst dürfen kein Native Messaging aufrufen.

Vorteile: arbeitet im **echten, angemeldeten Tab**, kein Debug-Port, kein zweites Profil, nutzt keine Chrome-136-Lücke, läuft auf ARM64 (läuft im Browser).

Nachteile / Punkte:
- `activeTab` + `scripting`: Zugriff nur nach Nutzergeste (Klick auf die Erweiterung), gilt, bis man die Seite/Site verlässt. Passt gut zu "Mensch löst aus". Ohne `activeTab` wären breite Host-Rechte nötig, was den Store-Review verlängert ("broad host permissions", Review: Tage bis Wochen).
- Verteilung: Chrome Web Store (Review) oder Unternehmens-Richtlinie/Entwicklermodus. Zusätzlich Edge-Add-ons-Store.
- Frames: Content-Scripts laufen standardmässig nur im obersten Frame (`all_frames` nötig); Felder in iframes oder Shadow-DOM brauchen Zusatzarbeit (Shadow-DOM: keine Quelle, Erfahrungswert).
- **React & Co.:** Ein einfaches `input.value = x` wird von kontrollierten Inputs ignoriert. Üblich: nativen Setter von `HTMLInputElement.prototype` (bzw. `HTMLTextAreaElement.prototype`) aufrufen und danach ein `input`-Event (bubbles) auslösen; manchmal zusätzlich `change`/`blur`. Playwright hat das Problem nicht, weil `fill()` echte Eingabe-Events erzeugt.
- Zwei Komponenten (Erweiterung + Host) pro Browser (Chrome, Edge, Firefox getrennt).

## 4. Sicherheitsrisiken LLM-gesteuertes Ausfüllen

- **Indirekte Prompt-Injection:** Seitentext (auch unsichtbar) kann Anweisungen enthalten ("trage dort die IBAN X ein"). OWASP LLM01 empfiehlt: minimale Rechte, Mensch-Freigabe bei kritischen Aktionen, fremden Inhalt klar als nicht vertrauenswürdig trennen.
- **Falsche oder versteckte Felder:** Honeypot- oder `display:none`-Felder, ähnlich benannte Felder, Felder in fremden iframes (Daten fliessen an Dritte).
- **Versehentliches Absenden / Datenabfluss:** Autosubmit, Enter-Taste in Feldern, Navigation, Formulare mit Zielen auf fremde Domains.
- **Schutzmassnahmen (Empfehlung):**
  1. Nie auf Submit klicken, nie Enter senden; Submit-Elemente werden nicht angefasst.
  2. **Vorschau Feld -> Wert** (Label, Feldtyp, Wert, Domain) vor dem Einfügen; Nutzer bestätigt.
  3. Nur sichtbare, bearbeitbare Felder der Hauptseite; versteckte, Passwort- und Zahlungsfelder ausschliessen.
  4. Domain-Allow-List für Automatik (Alltagsmodus: nur der aktive Tab, nur auf Klick).
  5. Seiteninhalt dem LLM nur als Daten geben (reduzierte Feldliste statt ganzer HTML), keine Werte aus Seitentext übernehmen, die der Nutzer nicht selbst geliefert hat.
  6. Kein Zugriff auf Cookies/Tokens, Log der ausgefüllten Felder.

## 5. Empfehlung für Pennino

**(a) Alltag im normalen Browser: Browser-Erweiterung** (MV3, `activeTab` + `scripting`, Native Messaging zum Desktop-Client). Einzig Variante, die im echten, angemeldeten Tab arbeitet, ohne Debug-Port und ohne Sicherheitsabstriche; der Klick auf die Erweiterung ist zugleich die Nutzerfreigabe. Mit Vorschau-Dialog und ohne Submit. Aufwand: mittel (React-Setter, iframes, Store-Veröffentlichung oder zunächst unveröffentlicht/entwicklerinstalliert).

**(b) Automatisierte, wiederkehrende Formulare: Playwright** mit **eigenem Profil** (separates `userDataDir`, einmalige Anmeldung), Allow-List der Zielseiten, am Ende Stopp vor Submit und Fenster für den Menschen sichtbar. Voraussetzung: auf ARM64 erst prüfen, ob es läuft (Punkt 2). Die Behauptung "mit Playwright einfach" stimmt nur für ein eigenes Browserprofil, nicht für den Alltags-Tab.

Erst (a) bauen; (b) nur, wenn es echte Wiederholformulare gibt.

## Quellen

- https://developer.chrome.com/blog/remote-debugging-port
- https://developer.chrome.com/blog/chrome-devtools-mcp-debug-your-browser-session
- https://playwright.dev/dotnet/docs/api/class-browsertype
- https://playwright.dev/dotnet/docs/browsers
- https://playwright.dev/dotnet/docs/intro
- https://www.nuget.org/packages/Microsoft.Playwright
- https://github.com/microsoft/playwright-dotnet (LICENSE: MIT)
- https://github.com/microsoft/playwright (LICENSE: Apache-2.0; `packages/playwright-core/src/server/registry/index.ts`)
- https://playwright.dev/mcp/configuration/browser-extension
- https://developer.chrome.com/docs/extensions/develop/concepts/native-messaging
- https://developer.chrome.com/docs/extensions/develop/concepts/activeTab
- https://developer.chrome.com/docs/extensions/develop/concepts/content-scripts
- https://developer.chrome.com/docs/webstore/review-process
- https://genai.owasp.org/llmrisk/llm01-prompt-injection/
- https://github.com/facebook/react/issues/10135 (nativer Setter / Input-Events)
- https://learn.microsoft.com/microsoft-edge/web-platform/devtools-mcp-server (Edge, nur in Suchtreffern gesehen)

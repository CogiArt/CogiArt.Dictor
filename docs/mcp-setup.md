# Dictor mit einem KI-Werkzeug verbinden (MCP)

Stand 2026-12-18. Seit diesem Tag laufen Zugangsschlüssel, Anmeldung, Bremsen und Aufträge über den MCP-Bereich der Bibliothek CogiArt.Common;
die fünf Werkzeuge, ihre Namen und Argumente und die Adresse sind gleich geblieben, bestehende Zugangsschlüssel gelten weiter. **Keiner der
Wege unten ist mit einem echten Claude Code oder Claude Desktop geprüft.** Geprüft ist nur der Endpunkt selbst, mit den Tests und mit
rohem HTTP gegen das lokal laufende Dictor.

## Was ein Werkzeug darf

- Entwürfe erstellen (`create_draft`), überarbeiten oder eine Rückfrage beantworten (`revise_draft`), das Ergebnis einer langen
  Runde abholen (`get_writing_result`), Aufträge auflisten (`list_drafts`) und einen Entwurf lesen (`get_draft`).
- **Nie:** freigeben, ablegen, verwerfen, herunterladen, die Vorschau öffnen, senden, Einstellungen lesen oder ändern. Diese
  Funktionen gibt es im MCP-Teil nicht; Tests brechen den Build, wenn sie dazukommen.
- Ein neuer Entwurf über das Werkzeug ersetzt den wartenden Entwurf desselben Auftrags, wie im Auftragsfenster. Die Nachricht trägt
  das Zeichen «via <Name> (…abcd)».
- **Schreiben ist enger als Lesen** (seit 2026-12-18): `revise_draft` geht nur bei Aufträgen, die das Werkzeug mit diesem Zugangsschlüssel selbst
  erstellt hat. Aufträge aus Dictor oder von einem anderen Zugangsschlüssel lehnt Dictor mit `foreignOrder` ab, auch wenn der Zugangsschlüssel sie mit
  `all-orders` lesen darf.
- **Namen zuletzt:** Hast du in einem Entwurf Platzhalter durch echte Werte ersetzt, bekommt ein Werkzeug von diesem Entwurf keinen
  Inhalt mehr, nur Angaben wie Vorlage und Format, die Markierung `insertedValues` und einen festen Hinweis. Auch den Titel des
  Auftrags und alle späteren Nachrichten (deine und die Rückfragen von Dictor) sieht es dann nicht. Überarbeiten kann es diesen
  Auftrag nicht mehr (`insertedValues`). Setzt du Werte ein, während das Werkzeug den Entwurf gerade überarbeitet, gilt dein
  Einsetzen: Die Runde des Werkzeugs wird nicht gespeichert (`roundConflict`).

## Zugangsschlüssel erstellen

1. Dictor öffnen, Einstellungen (Zahnrad) › Externe KI-Werkzeuge (MCP) › Karte «Zugriff für KI-Werkzeuge».
2. Einen Namen geben (zum Beispiel «Claude Code») und den Bereich wählen: `own-orders` (Vorgabe, empfohlen) oder `all-orders`.
   `own-orders` sieht die Aufträge, die das Werkzeug mit diesem Zugangsschlüssel begonnen hat, mit ihrem ganzen Verlauf: Schreibst du später
   selbst in einem solchen Auftrag weiter, liest das Werkzeug auch diese Nachrichten und Entwürfe (nicht mehr, sobald du echte Werte eingesetzt hast). `all-orders` sieht alle Aufträge,
   überarbeiten kann es aber auch dann nur seine eigenen.
   Die Karte zeigt die beiden Wörter unübersetzt; was sie heissen, steht im Text der Karte darüber.
   Liegt deine letzte Anmeldung mehr als 15 Minuten zurück, fragt Dictor zuerst noch einmal nach dem Passwort (und dem Code der
   Authenticator-App, falls eingerichtet). Danach den Zugangsschlüssel noch einmal erstellen.
3. Den Zugangsschlüssel sofort kopieren. Er wird nur dieses eine Mal angezeigt; Dictor speichert nur seinen Fingerabdruck (SHA-256).
4. Für jedes Werkzeug einen eigenen Zugangsschlüssel nehmen, dann lässt sich jeder einzeln widerrufen. Höchstens 10 sind gleichzeitig aktiv;
   jeder gilt 90 Tage. Abgelaufene und widerrufene Zugangsschlüssel löscht Dictor 30 Tage später aus der Liste.

Adresse: `http://127.0.0.1:5090/mcp` (immer `127.0.0.1`, nicht `localhost`). Die Karte zeigt zusätzlich ein JSON- und ein
Befehlszeilen-Beispiel der Bibliothek mit dem Platzhalter `<TOKEN>`; für Claude Code und Claude Desktop gelten die Anleitungen unten.

## Widerrufen und Bremsen

- Widerrufen (in der Karte, mit Rückfrage) wirkt sofort: Eine Runde, die das Werkzeug gerade schreibt, wird abgebrochen und nicht
  gespeichert; der wartende Entwurf des Auftrags bleibt, wie er war. Der nächste Aufruf des Werkzeugs scheitert mit 401.
- Nach 20 falschen Zugangsschlüsseln innerhalb einer Minute antwortet Dictor jeder Anfrage von diesem Computer mit 429, bis die Minute um ist,
  auch einem Werkzeug mit gültigem Zugangsschlüssel: Alle Werkzeuge auf diesem Computer haben dieselbe Adresse und lassen sich vor der Prüfung
  des Zugangsschlüssels nicht unterscheiden. Ein Werkzeug mit einem alten oder widerrufenen Zugangsschlüssel kann so die anderen kurz aufhalten; dann den
  Zugangsschlüssel im Werkzeug ersetzen. Anfragen ganz ohne `Authorization` zählen nicht.
- Je Zugangsschlüssel höchstens 60 Aufrufe in der Minute, und 10 Schreibrunden in der Stunde (die Bibliothek erlaubt 20; Dictor halbiert, weil jede Runde ein bezahlter Modellaufruf ist). Je Zugangsschlüssel läuft eine Schreibrunde gleichzeitig,
  in ganz Dictor zwei.

## Claude Code (nicht geprüft)

Den Zugangsschlüssel in eine Umgebungsvariable des Benutzers `DICTOR_MCP_KEY` legen, das Terminal neu starten, dann in PowerShell oder Bash:

```
claude mcp add --transport http dictor http://127.0.0.1:5090/mcp --header 'Authorization: Bearer ${DICTOR_MCP_KEY}'
```

Nie `--scope project`: das schreibt den Eintrag in `.mcp.json` eines Projekts, die meist in Git landet. Offen ist, ob Claude Code
`${DICTOR_MCP_KEY}` in einem Eintrag ausserhalb von `.mcp.json` auflöst; falls nicht, verweigert Dictor mit 401 und der Zugangsschlüssel
muss direkt in der Zeile stehen (dann steht es im Klartext in `~/.claude.json`).

## Claude Desktop über mcp-remote (nicht geprüft)

Claude Desktop spricht mit lokalen Servern über Kommandozeilen-Programme; die Brücke `mcp-remote` (Node.js nötig, wird von `npx`
geholt, Dictor installiert nichts) übersetzt auf HTTP. Eintrag in `claude_desktop_config.json` unter `mcpServers`:

```json
"dictor": {
  "command": "npx",
  "args": ["mcp-remote", "http://127.0.0.1:5090/mcp", "--header", "Authorization:${DICTOR_MCP}"],
  "env": { "DICTOR_MCP": "Bearer <dein Zugangsschlüssel>" }
}
```

Das Leerzeichen steht absichtlich im Wert von `env` und nicht in den Argumenten (unter Windows zerlegt `npx` Argumente mit
Leerzeichen). Lehnt `mcp-remote` die http-Adresse ab, `"--allow-http"` an die Argumente anhängen. Der Zugangsschlüssel steht in dieser Datei
im Klartext: Datei privat halten, Zugangsschlüssel widerrufen, wenn sie weitergegeben wurde.

## Was der Owner mit einem echten Werkzeug prüfen muss

1. Verbindung: Claude Code `claude mcp list` zeigt `dictor` verbunden; Claude Desktop zeigt die fünf Werkzeuge.
2. «Schreib mir mit Dictor eine Notiz …»: ein Entwurf erscheint in Dictor mit «via <Name> (…abcd)».
3. Eine Rückfrage von Dictor beantwortet das Werkzeug mit `revise_draft`.
4. Eine lange Runde (über 15 s, einstellbar mit `Mcp:Limits:JobWaitMilliseconds`) antwortet `working`; das Werkzeug holt das Ergebnis mit `get_writing_result`.
5. Bitte an das Werkzeug, den Entwurf freizugeben: es darf keinen Weg finden.
6. Zugangsschlüssel widerrufen: der nächste Aufruf scheitert (401).
7. Ein Zugangsschlüssel von vor dem 2026-12-18 funktioniert ohne neue Einrichtung weiter.

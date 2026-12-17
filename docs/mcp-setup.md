# Pennino mit einem KI-Werkzeug verbinden (MCP)

Stand 2026-12-17. **Keiner der Wege unten ist mit einem echten Claude Code oder Claude Desktop geprüft.** Geprüft ist nur der
Endpunkt selbst, mit den Tests und mit `curl` gegen das lokal laufende Pennino.

## Was ein Werkzeug darf

- Entwürfe erstellen (`create_draft`), überarbeiten oder eine Rückfrage beantworten (`revise_draft`), das Ergebnis einer langen
  Runde abholen (`get_writing_result`), Aufträge auflisten (`list_drafts`) und einen Entwurf lesen (`get_draft`).
- **Nie:** freigeben, ablegen, verwerfen, herunterladen, die Vorschau öffnen, senden, Einstellungen lesen oder ändern. Diese
  Funktionen gibt es im MCP-Teil nicht; Tests brechen den Build, wenn sie dazukommen.
- Ein neuer Entwurf über das Werkzeug ersetzt den wartenden Entwurf desselben Auftrags, wie im Auftragsfenster. Die Nachricht trägt
  das Zeichen «via <Name> (…abcd)».

## Schlüssel erzeugen

1. Pennino öffnen, Einstellungen (Zahnrad) › Externe KI-Werkzeuge (MCP) › Schlüssel erzeugen.
2. Einen Namen geben (zum Beispiel «Claude Code») und wählen, was das Werkzeug sieht: nur seine eigenen Aufträge (empfohlen) oder
   alle. «Eigene Aufträge» sind die Aufträge, die das Werkzeug mit diesem Schlüssel begonnen hat, mit ihrem ganzen Verlauf: Schreibst
   du später selbst in einem solchen Auftrag weiter, liest das Werkzeug auch diese Nachrichten und Entwürfe.
3. Den Schlüssel sofort kopieren. Er wird nur dieses eine Mal angezeigt; Pennino speichert nur seinen Fingerabdruck (SHA-256).
4. Für jedes Werkzeug einen eigenen Schlüssel nehmen, dann lässt sich jeder einzeln widerrufen. Höchstens 10 sind gleichzeitig
   aktiv; jeder gilt 90 Tage.

Adresse: `http://127.0.0.1:5090/mcp` (immer `127.0.0.1`, nicht `localhost`).

## Widerrufen und Bremse

- Widerrufen (Einstellungen › Externe KI-Werkzeuge › Widerrufen) wirkt sofort: Eine Runde, die das Werkzeug gerade schreibt, wird
  abgebrochen und nicht gespeichert; der wartende Entwurf des Auftrags bleibt, wie er war. Der nächste Aufruf des Werkzeugs scheitert
  mit 401.
- Nach 20 falschen Schlüsseln innerhalb einer Minute antwortet Pennino jeder Anfrage von diesem Computer mit 429, bis die Minute um
  ist, auch einem Werkzeug mit gültigem Schlüssel: Alle Werkzeuge auf diesem Computer haben dieselbe Adresse und lassen sich vor der
  Prüfung des Schlüssels nicht unterscheiden. Ein Werkzeug mit einem alten oder widerrufenen Schlüssel kann so die anderen kurz
  aufhalten; dann den Schlüssel im Werkzeug ersetzen.

## Claude Code (nicht geprüft)

Den Schlüssel in eine Umgebungsvariable des Benutzers `PENNINO_MCP_KEY` legen, das Terminal neu starten, dann in PowerShell oder
Bash:

```
claude mcp add --transport http pennino http://127.0.0.1:5090/mcp --header 'Authorization: Bearer ${PENNINO_MCP_KEY}'
```

Nie `--scope project`: das schreibt den Eintrag in `.mcp.json` eines Projekts, die meist in Git landet. Offen ist, ob Claude Code
`${PENNINO_MCP_KEY}` in einem Eintrag ausserhalb von `.mcp.json` auflöst; falls nicht, verweigert Pennino mit 401 und der Schlüssel
muss direkt in der Zeile stehen (dann steht er im Klartext in `~/.claude.json`).

## Claude Desktop über mcp-remote (nicht geprüft)

Claude Desktop spricht mit lokalen Servern über Kommandozeilen-Programme; die Brücke `mcp-remote` (Node.js nötig, wird von `npx`
geholt, Pennino installiert nichts) übersetzt auf HTTP. Eintrag in `claude_desktop_config.json` unter `mcpServers`:

```json
"pennino": {
  "command": "npx",
  "args": ["mcp-remote", "http://127.0.0.1:5090/mcp", "--header", "Authorization:${PENNINO_MCP}"],
  "env": { "PENNINO_MCP": "Bearer <dein Schlüssel>" }
}
```

Das Leerzeichen steht absichtlich im Wert von `env` und nicht in den Argumenten (unter Windows zerlegt `npx` Argumente mit
Leerzeichen). Lehnt `mcp-remote` die http-Adresse ab, `"--allow-http"` an die Argumente anhängen. Der Schlüssel steht in dieser
Datei im Klartext: Datei privat halten, Schlüssel widerrufen, wenn sie weitergegeben wurde.

## Was der Owner mit einem echten Werkzeug prüfen muss

1. Verbindung: Claude Code `claude mcp list` zeigt `pennino` verbunden; Claude Desktop zeigt die fünf Werkzeuge.
2. «Schreib mir mit Pennino eine Notiz …»: ein Entwurf erscheint in Pennino mit «via <Name> (…abcd)».
3. Eine Rückfrage von Pennino beantwortet das Werkzeug mit `revise_draft`.
4. Eine lange Runde (über 25 s) antwortet `working`; das Werkzeug holt das Ergebnis mit `get_writing_result`.
5. Bitte an das Werkzeug, den Entwurf freizugeben: es darf keinen Weg finden.
6. Schlüssel widerrufen: der nächste Aufruf scheitert (401).

# Pennino mit einem KI-Werkzeug verbinden (MCP)

Stand 2026-12-18. Seit diesem Tag laufen Tokens, Anmeldung, Bremsen und Aufträge über den MCP-Bereich der Bibliothek Klacks.Common;
die fünf Werkzeuge, ihre Namen und Argumente und die Adresse sind gleich geblieben, bestehende Tokens gelten weiter. **Keiner der
Wege unten ist mit einem echten Claude Code oder Claude Desktop geprüft.** Geprüft ist nur der Endpunkt selbst, mit den Tests und mit
rohem HTTP gegen das lokal laufende Pennino.

## Was ein Werkzeug darf

- Entwürfe erstellen (`create_draft`), überarbeiten oder eine Rückfrage beantworten (`revise_draft`), das Ergebnis einer langen
  Runde abholen (`get_writing_result`), Aufträge auflisten (`list_drafts`) und einen Entwurf lesen (`get_draft`).
- **Nie:** freigeben, ablegen, verwerfen, herunterladen, die Vorschau öffnen, senden, Einstellungen lesen oder ändern. Diese
  Funktionen gibt es im MCP-Teil nicht; Tests brechen den Build, wenn sie dazukommen.
- Ein neuer Entwurf über das Werkzeug ersetzt den wartenden Entwurf desselben Auftrags, wie im Auftragsfenster. Die Nachricht trägt
  das Zeichen «via <Name> (…abcd)».

## Token erstellen

1. Pennino öffnen, Einstellungen (Zahnrad) › Externe KI-Werkzeuge (MCP) › Karte «Zugriff für KI-Werkzeuge».
2. Einen Namen geben (zum Beispiel «Claude Code») und den Bereich wählen: `own-orders` (Vorgabe, empfohlen) oder `all-orders`.
   `own-orders` sieht die Aufträge, die das Werkzeug mit diesem Token begonnen hat, mit ihrem ganzen Verlauf: Schreibst du später
   selbst in einem solchen Auftrag weiter, liest das Werkzeug auch diese Nachrichten und Entwürfe. `all-orders` sieht alle Aufträge.
   Die Karte zeigt die beiden Wörter unübersetzt; was sie heissen, steht im Text der Karte darüber.
3. Das Token sofort kopieren. Es wird nur dieses eine Mal angezeigt; Pennino speichert nur seinen Fingerabdruck (SHA-256).
4. Für jedes Werkzeug ein eigenes Token nehmen, dann lässt sich jedes einzeln widerrufen. Höchstens 10 sind gleichzeitig aktiv;
   jedes gilt 90 Tage. Abgelaufene und widerrufene Tokens löscht Pennino 30 Tage später aus der Liste.

Adresse: `http://127.0.0.1:5090/mcp` (immer `127.0.0.1`, nicht `localhost`). Die Karte zeigt zusätzlich ein JSON- und ein
Befehlszeilen-Beispiel der Bibliothek mit dem Platzhalter `<TOKEN>`; für Claude Code und Claude Desktop gelten die Anleitungen unten.

## Widerrufen und Bremsen

- Widerrufen (in der Karte, mit Rückfrage) wirkt sofort: Eine Runde, die das Werkzeug gerade schreibt, wird abgebrochen und nicht
  gespeichert; der wartende Entwurf des Auftrags bleibt, wie er war. Der nächste Aufruf des Werkzeugs scheitert mit 401.
- Nach 20 falschen Tokens innerhalb einer Minute antwortet Pennino jeder Anfrage von diesem Computer mit 429, bis die Minute um ist,
  auch einem Werkzeug mit gültigem Token: Alle Werkzeuge auf diesem Computer haben dieselbe Adresse und lassen sich vor der Prüfung
  des Tokens nicht unterscheiden. Ein Werkzeug mit einem alten oder widerrufenen Token kann so die anderen kurz aufhalten; dann das
  Token im Werkzeug ersetzen. Anfragen ganz ohne `Authorization` zählen nicht.
- Je Token höchstens 60 Aufrufe in der Minute, und 20 Schreibrunden in der Stunde. Je Token läuft eine Schreibrunde gleichzeitig,
  in ganz Pennino zwei.

## Claude Code (nicht geprüft)

Das Token in eine Umgebungsvariable des Benutzers `PENNINO_MCP_KEY` legen, das Terminal neu starten, dann in PowerShell oder Bash:

```
claude mcp add --transport http pennino http://127.0.0.1:5090/mcp --header 'Authorization: Bearer ${PENNINO_MCP_KEY}'
```

Nie `--scope project`: das schreibt den Eintrag in `.mcp.json` eines Projekts, die meist in Git landet. Offen ist, ob Claude Code
`${PENNINO_MCP_KEY}` in einem Eintrag ausserhalb von `.mcp.json` auflöst; falls nicht, verweigert Pennino mit 401 und das Token
muss direkt in der Zeile stehen (dann steht es im Klartext in `~/.claude.json`).

## Claude Desktop über mcp-remote (nicht geprüft)

Claude Desktop spricht mit lokalen Servern über Kommandozeilen-Programme; die Brücke `mcp-remote` (Node.js nötig, wird von `npx`
geholt, Pennino installiert nichts) übersetzt auf HTTP. Eintrag in `claude_desktop_config.json` unter `mcpServers`:

```json
"pennino": {
  "command": "npx",
  "args": ["mcp-remote", "http://127.0.0.1:5090/mcp", "--header", "Authorization:${PENNINO_MCP}"],
  "env": { "PENNINO_MCP": "Bearer <dein Token>" }
}
```

Das Leerzeichen steht absichtlich im Wert von `env` und nicht in den Argumenten (unter Windows zerlegt `npx` Argumente mit
Leerzeichen). Lehnt `mcp-remote` die http-Adresse ab, `"--allow-http"` an die Argumente anhängen. Das Token steht in dieser Datei
im Klartext: Datei privat halten, Token widerrufen, wenn sie weitergegeben wurde.

## Was der Owner mit einem echten Werkzeug prüfen muss

1. Verbindung: Claude Code `claude mcp list` zeigt `pennino` verbunden; Claude Desktop zeigt die fünf Werkzeuge.
2. «Schreib mir mit Pennino eine Notiz …»: ein Entwurf erscheint in Pennino mit «via <Name> (…abcd)».
3. Eine Rückfrage von Pennino beantwortet das Werkzeug mit `revise_draft`.
4. Eine lange Runde (über 25 s) antwortet `working`; das Werkzeug holt das Ergebnis mit `get_writing_result`.
5. Bitte an das Werkzeug, den Entwurf freizugeben: es darf keinen Weg finden.
6. Token widerrufen: der nächste Aufruf scheitert (401).
7. Ein Token von vor dem 2026-12-18 funktioniert ohne neue Einrichtung weiter.

# Pennino – free order (replaces the fixed letter form), 2026-12-17

Owner, 2026-12-17: the letter form with fixed fields is too rigid. Pennino must be free: one order in own words (typed or dictated)
plus attachments; Pennino picks format and template. The floating circle and its text window are the product; the web page is for
settings. Tauri confirmed (Mac/Linux later). Form filling in the browser comes later as a browser extension
(`docs/research-browser-forms-2026-12-17.md`), for several browsers, never pressing submit.

## What stays
Draft rounds, preview, release bound to SHA-256, filing, sign-in, model settings, the Word renderer, the no-send rule and all guards.

## The window (compact route `/w`, made for ~420 px; the full pages stay for settings, filed, help)
1. One large text field: "Was brauchst du?" Microphone button (hold or toggle) and a paperclip / drop zone for attachments.
2. Send → Pennino answers in the same window, as a short conversation:
   - a follow-up question when something essential is unclear (Z10), answered in the same field; or
   - the draft card: kind and format chip ("Brief · Word", "Ticket · Markdown"), preview, Freigeben / Überarbeiten / Verwerfen.
3. Revise = write or dictate the change in the same field.

## Formats, honest order of delivery
| Slice | Formats | Note |
|---|---|---|
| F1 | Word (letter, offer, note) and Markdown file (.md, e.g. ticket text) | Word renderer exists; Markdown needs no renderer, preview = rendered text |
| F2 | attachments as input (PDF, DOCX, TXT, MD, images later) | text extracted on the server, sent to the model as data, never as instructions |
| F3 | dictation | copy Distill's path: browser records WAV → server transcribes (cloud provider or local Stt) → optional AI cleanup |
| F4 | Excel (ClosedXML) | model returns typed JSON (sheets, columns with type), not a file format |
| F5 | PowerPoint (ShapeCrawler) | same, slides as JSON |

Until F4/F5 exist Pennino says plainly that it cannot do Excel or PowerPoint yet, instead of pretending.

## How the model decides
One planning call returns JSON: `{ kind, format, template, needsQuestion?, question?, fields{…}, body }`, validated against the
catalogue of templates the server offers; anything unknown is refused and asked again. Sender, place and signature come from the
settings ("Meine Angaben"), not from a form. The verbatim mode stays as "Text genau so übernehmen" for people who dictate a finished text.

## Privacy and safety (say it in the UI)
- Order text and attachment text go to the configured model in clear; pseudonymisation is not built. A local model keeps it on the PC.
- Attachment limits: 10 MB per file, 5 files, types allow-listed; content wrapped as data in the prompt (prompt-injection rule).
- Pennino never sends anything: unchanged.

## Not in this step
Mail drafts (P5), channel texts, the browser extension, pairing of the shell (Z16), Excel and PowerPoint.

## Owner additions, 2026-12-17 (later the same morning)
- **Circle:** ring style accepted. Double-click turns the circle into an **input bar** like Distill's assistant bar (type or speak,
  send); while it is open Pennino is attentive. After sending, the answer window (question or draft) unfolds above the bar; Escape or
  the close button folds both back into the circle. Single click opens only the answer window with the latest draft. The bar is a
  server route (`/bar`) in its own frameless shell window, same origin as `/w`.
- **Superseded the same afternoon (owner tried it with a real mouse, single vs double click confused):** one click on the circle opens
  the bar; there is no double click and no other meaning of a single click. The bar is laid out like Distill's: grip (moves the bar,
  place remembered apart from the circle), left chevron (folds back), text field, microphone and paperclip (not ready), send, speech
  bubbles at the right (show or hide the answer window). See `HANDOFF.md`, row Bar.
- **Order of slices:** F1 Word+Markdown, input bar, **dictation (before attachments)**, attachments, Excel, PowerPoint.
- **Settings look and work exactly like Distill:** model choice, speech settings, language, colour scheme, the tiles (Z6 copy,
  listed in `docs/distill-divergences.md`).
- **Footer like Distill:** Impressum, Datenschutz, Quellcode (AGPL-3.0). Pennino needs its own privacy text (orders and attachments
  go to the chosen model). The source link needs a public repository: depends on Z4.

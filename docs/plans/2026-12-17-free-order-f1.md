# Pennino F1 – free order, Word and Markdown (plan)

Design: `docs/design-free-order-2026-12-17.md` (owner approved 2026-12-17: "Passt so, fang mit Word und Markdown an").
Base: P1 on main (orders, draft rounds, preview, release bound to SHA-256, filing, model settings, LlmComposer — live call works,
see `docs/e2e-2026-12-17.md`). Global rules from `docs/plans/2026-12-16-pennino-p1-local.md` keep applying (header, one type per file,
English comments only, constants, guards, no send code, loopback only, X-Pennino-Request on writes).

## Backend
1. **"Meine Angaben" settings** (`GET/PUT api/settings/profile`): sender block, place, signature, default language (de|en). Stored in
   the database. Used for every letter/offer; the order never carries them.
2. **Template catalogue** (server-side, code, no files): `letter` (Word), `offer` (Word: positions table, total, validity, payment
   terms), `note` (Word: title + body, no address block), `markdown` (Markdown file, e.g. ticket text). Each entry: key, format
   (docx|md), short description for the model, required fields. `GET api/templates` returns it.
3. **Free order** `POST api/orders` body `{ "text": "...", "verbatim": false, "templateKey": null }`:
   - `verbatim: false` (needs a model): one planning call, JSON answer validated strictly against the catalogue:
     `{ "action": "draft" | "question", "question": "...", "templateKey": "...", "fields": {...}, "body": "<markdown>" }`.
     Unknown template, missing required field, malformed JSON → one retry with the validation error, then `modelFailed`.
   - `action: question` → order state `AwaitingAnswer`, the question is stored as a message, no draft yet. The answer goes through
     `POST api/orders/{id}/messages` (same as revise) and the planning call runs again with the whole conversation.
   - `verbatim: true` (no model needed): `templateKey` required (`note` or `markdown` or `letter`), text taken as is.
   - No model configured and `verbatim: false` → `noModel` (UI then offers verbatim).
4. **Markdown output**: the draft file is the UTF-8 `.md` text itself (normalised line endings, final newline, deterministic);
   SHA-256 over those bytes; release/download unchanged (`text/markdown; charset=utf-8`, `.md`). No LibreOffice for it.
5. **Offer renderer**: Word, positions table from `fields.positions[] {description, quantity, unit, unitPrice}`, the server computes
   line totals and the grand total (never trust model arithmetic), currency from fields (default CHF), Swiss number format for de.
6. The old form fields (sender, recipient, salutation … in the order body) are removed from the API; recipient, subject, salutation,
   closing become template fields the model fills. Update `docs/api.md`.
7. Prompt: `Knowledge/plan-order.md` (English instructions, answer in the user's language). The order text is the user's own; still
   tell the model that quoted material inside it is data.
8. Tests: planning-JSON validation (unit), question round-trip, verbatim markdown, offer totals computed server-side, determinism of
   md bytes, release of an md draft, guards still green. Fake model in tests; the live test stays opt-in.

## UI
1. **Compact route `/w`** for the floating window (~420 px wide): conversation view. Bottom: one large textarea "Was brauchst du?",
   send button, a "Text genau so übernehmen" toggle with a format select (shown when toggled or when no model is configured),
   microphone and paperclip shown disabled with tooltip "kommt bald" (F2/F3). Above: messages (the user's orders, Pennino's
   questions) and the draft card (format chip "Brief · Word" / "Ticket · Markdown", preview, Freigeben / Überarbeiten / Verwerfen).
   Revise = type into the same field. Progress state while the model works (up to 120 s), cancel not needed.
2. Markdown preview: rendered with a safe renderer (no raw HTML, links not clickable or opened externally), plus "Als Text zeigen".
3. A one-line privacy note in `/w`: "Dein Auftrag geht an <Modellname>. Pennino versendet nichts." Local model → "bleibt auf deinem PC".
4. Settings page: new section "Meine Angaben". The old `/new` form is removed; `/` redirects to `/w`. Drafts, filed, help stay.
5. i18n de/en, guard specs green, lint clean, `npm run build` into wwwroot.

## Done when
`dotnet test` and `ng test` green, `npm run build` ok, and by hand through the API (curl or a small script): a free order
"Offerte an … drei Beratungstage" with the live model yields an offer draft with a correct server-computed total; "Schreib mir ein
Ticket: Login-Seite lädt langsam" yields a Markdown draft; a vague order yields a question. Commit on main; update HANDOFF.

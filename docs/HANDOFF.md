# Pennino hand-off

Plan: `docs/plans/2026-12-16-pennino-p1-local.md`. Decisions: `docs/decisions-2026-12-16-night.md`.
Spec (German): `C:\SourceCode\docs\superpowers\specs\2026-12-16-pennino-design.md`.

## State

| Task | State | Commit | Notes |
|---|---|---|---|
| 1 Skeleton + Distill copy | done | 12ca707 | One commit with Task 2: a Task-1-only state was never built or tested on its own, so it was not split. Copied files: `docs/distill-divergences.md`. Start gates: loopback binding, DB name `pennino*`. |
| 2 Persistence + session | done | 12ca707 | Migration `Initial` (owner_account, owner_session). 96 tests green (`dotnet test`, 3 s). Smoke run: listens on `http://127.0.0.1:5090` only, `--urls http://0.0.0.0:5090` refused, `localhost` → 308 to `127.0.0.1:5090`, POST without header 403. |
| 3 Document pipeline | done | 2e9f514, 35457df | Own Markdown parser (no Markdig), block model in `Domain/Models/Documents`, `WordLetterRenderer` builds the .docx in code (no template file): named styles, numbering (every numbered list restarts at 1), tables, page breaks, letter fields as tagged content controls (`sender`, `recipient`, `date`, `subject`, `salutation`, `body`, `closing`, `signature`). Every result passes `OpenXmlValidationGate` (Office 2019, 0 errors). Same letter + same clock = same bytes (fixed part ids, hand-written `docProps/core.xml`, zip entries rewritten with a fixed timestamp). Config section `Letter` (`Place`, default empty = date only; `CultureName`, default `de-CH`). |
| 4 Preview converter | done | 2e9f514, 35457df | `LibreOfficePreviewConverter` (config `Preview:SofficePath`, optional `Preview:ProfilePath`; own profile `%LOCALAPPDATA%\Klacks.Pennino\lo-profile`), one conversion at a time, 60 s timeout kills only its own process tree, temp folder deleted. Measured on this PC: first conversion 10.8 s (profile is built), then 1.9 s. Samples: `docs/samples/sample-letter.docx` and `.pdf` (2 pages), written by the `[Explicit]` test `SampleOutputWriter`. 168 tests green; of the 4 `LibreOffice` tests 2 really start soffice (conversion and two parallel conversions), and they passed, not skipped. The timeout/kill path is implemented but was never exercised. The .docx is byte-identical across test runs (checked by re-running `SampleOutputWriter`); the PDF is not (LibreOffice stamps it). |
| 5 Orders, drafts, release | done | 3907019 | Migration `Orders` (tables `writing_order`, `order_message`, `draft`, `draft_file`, `filing`). Synchronous pipeline compose → parse → render → validate → store .docx + SHA-256 → preview (a `PreviewConversionException` gives a draft with `previewAvailable=false`). Files in `LocalFileStore` (`Files:Root`, default `%LOCALAPPDATA%\Klacks.Pennino\files`; keys made by the store, written via temp file + move). Release only through `ReleaseDraftCommandHandler` → `DraftReleaseService` → `FilingWriter` (guarded by `ReleaseAccessGuardTests`): state check, hash check (any case), stored bytes re-hashed, a copy filed; order row locked first by release and revision alike. API contract: `docs/api.md`. 206 tests green; A2 ran with the real LibreOffice (2 s), the other order tests use a stub preview. |
| 6 LLM | done | 6dd6525, 3ec9441 | Provider closure copied and cut to one non-streaming OpenAI-compatible call below `Infrastructure/Llm/` (list: `docs/distill-divergences.md`). One-row table `llm_setting` (migration `LlmSettings`), key encrypted with Data Protection, never returned. Routes `GET/PUT/DELETE api/settings/llm`, `POST api/settings/llm/test`; presets DeepSeek, OpenAI, local (`http://127.0.0.1:11434/v1/`). `LlmComposer`: prompt `Knowledge/compose-letter.md` (embedded), owner texts in `<order_text>` blocks (block tags stripped from values), lenient header parse, form values win over model values; unreadable or truncated answer → verbatim draft with `composeWarning`; failed call → 502 `modelFailed` + `reason`; no model → 409 `noModel`. 268 tests green (no network: fake provider, fake HTTP handler, a closed local port). The live test `LiveLlmComposerTests` (explicit, category `LiveLlm`, key from `PENNINO_TEST_LLM_KEY`) was **not run**: the variable is not set on this PC. |
| 7 UI | done | 456131e, 3aada1f | `Klacks.Pennino.Ui` (Angular 22, base copied from Distill.Ui `ae4deec6`, list in `docs/distill-divergences.md`). Pages: setup, sign-in, new order, drafts, draft card `/orders/:id` (pdf.js canvas preview, short hash, release → download, revise, discard with in-page confirm), filed (download), settings (model, language, theme), help (i18n de/en). `npm run build` (= `ng build` + index CSP check) writes into `Klacks.Pennino.Api/wwwroot` (git-ignored, not committed). `ng test`: 18 files, 152 specs green (Vitest/jsdom, includes 8 guard specs: the 7 of the brief plus no-autofill for the API key field); `ng lint` clean. Initial bundle 814 kB raw; pdf.js (452 kB) and its worker (1.2 MB) are lazy. Not yet run in a browser. |
| Shell (Tauri, P9 start) | first version | be6fe62 | `Klacks.Pennino.Shell` (tauri 2.13.1, not the v3 alpha; `scripts/start-shell.ps1`, `-Open` shows the text window at start, `-Rebuild`). Circle 64 px (logical) transparent, undecorated, always on top, not in the taskbar; click toggles the text window, a move of 4 px with the button held drags. Text window 420x640 loads the server URL, opens beside the circle inside the work area, hides on close. Tray: Fenster öffnen, Einstellungen (`/settings`), Beenden (only way to quit). Settings file `%APPDATA%\ch.klacks-software.pennino.shell\shell-settings.json` (`serverUrl`, `circlePosition`); `serverUrl` only https, or http to loopback (`server_url.rs`, the one place); invalid → default `http://127.0.0.1:5090/`. 16 Rust tests (`cargo test -j 2`). **Verified by running** (2026-12-17, via the WebView2 DevTools port of the test process and Win32 window queries, no mouse input): process stays up, page loads, circle 128x128 physical px at 200 % scale, synthetic `mousedown`/`mouseup` on the circle page (the click path of `circle.js`, also with a 2 px move in between) hides and shows the text window, so the script loads under the CSP, from the server page `circle_toggle`, `circle_start_drag` and `plugin:window\|hide` are denied by the ACL, sign-in through the real form works (`signedIn: true`, cookie not visible to JS), sign-in survives a restart, sign-out (POST with header) 204, a moved circle is saved and restored after restart, `about:blank` in the text window is blocked (page stays), the circle corners show the desktop behind in a capture of the circle window (transparent), stopping the PID leaves no WebView2 child. Circle style after owner feedback 2026-12-17: purple ring (5 of 56 px) on a white disc, feather in the ring colour, darker ring and feather on hover; app and tray icon in the same style. **Not verified:** a real mouse click and the drag (≥ 4 px, not triggered synthetically: a native move loop without a pressed button could grab the desktop), the tray menu (no clicks were made), external http(s) links to the browser (not tried, the owner's browser was in use), Einstellungen navigation, the .docx download in WebView2 (default WebView2 download, no handler), multi-monitor, a different DPI. |
| F1 Free order (Word + Markdown) | done | 534e775, db740e4 (+ deletions swept into de8eb60, 544a199) | Plan `docs/plans/2026-12-17-free-order-f1.md`. One planning call (JSON, `Knowledge/plan-order.md` + fixed catalogue letter/offer/note/markdown), strict validation, one retry with the error, then `modelFailed`/`InvalidAnswer`. Turn = question or draft; order state `AwaitingAnswer`. Offer totals computed by the server (`OfferCalculator`), Word offer gets a positions table (de-CH `3'600.00`). Markdown drafts as deterministic `.md` (LF, one final newline, no BOM), no PDF preview. Owner details in `owner_profile` (`api/settings/profile`), never sent to the model. Migration `FreeOrder` (hand-written, data-migrating; tested Up and Down on a copy, then applied to the live DB at restart: 3 orders, 1 filing, model key kept, profile seeded from the old orders). UI: `/w` answer window (420 px, outside the nav), shared `app-order-input` + `OrderPostingService` (BroadcastChannel `pennino`, `{type:'order-created', orderId}` after a successful POST; `/w` picks it up), safe Markdown preview (no HTML), "Meine Angaben" in settings, `/new` removed, `/` → `/w`. `dotnet test` 295 green (incl. LibreOffice); `ng test` 22 files / 173 green; `ng lint` clean; `npm run build` ok. **Live (DeepSeek `deepseek-chat`, 2026-12-17):** offer "Muster AG, drei Beratungstage à CHF 1200" → template `offer`, 1 position 3 × 1200, `total` 3600, Word text shows `1'200.00` / `3'600.00` / `Total CHF 3'600.00`; "Schreib mir ein Ticket: Login-Seite lädt langsam" → `markdown`, 604 bytes, no BOM, no CR, one final LF, file hash = draft hash; "Mach mir bitte was für den Kunden." → `AwaitingAnswer`, question "Was für ein Dokument soll es für den Kunden sein, und worum geht es inhaltlich?", answered → round 2 `note` draft. Old filing downloads with SHA-256 594d5bd1…741b. |
| 8 E2E + scripts | open | | |
| 9 Extras | open | | |

## Open issues

- **F1: staged deletions landed in foreign commits.** The coordinator commits `de8eb60` (docs) and `544a199` (README) took files
  that the F1 session had staged with `git rm` (old composer files, then three UI model/service files). HEAD did not build between
  `de8eb60` and `534e775` (API) and between `544a199` and `db740e4` (UI). Fixed by the next F1 commits; history not rewritten.
  Lesson: stage deletions only right before the own commit while other sessions commit in the same tree.
- **F1 UI never opened in a browser** (owner's browser in use, no Chrome tools allowed). Unverified: the `/w` layout at 420 px, the
  progress line, the BroadcastChannel between two real windows, the settings page at 420 px (the shell has a narrow layout and the
  header home link leads back to `/w`), dark theme of the bubbles.
- **F1 money in the UI** uses `Intl.NumberFormat('de-CH')`, whose group separator is `’` (U+2019); the Word file uses the ASCII
  apostrophe. Display only.
- **F1 draft `fields` in the API answer contain `null` members** (stored JSON omits them). Harmless; clients must accept nulls.
- **F1 the model may answer a vague order with a draft instead of a question**; only the prompt steers this. The live vague check
  asked, but that is one sample.
- **Superseded by F1:** older notes below about `composeWarning`, `useModel`, form fields, `compose-letter.md` and the
  sender in localStorage (`pennino.sender`) describe P1; F1 removed all of them.
- **F1 old drafts:** the old model order without a template (`template_key ''`) keeps its migrated letter draft; old drafts have
  `fields_json` but no positions. Markdown and question rounds of the old data do not exist.

- **Shell: no single-instance guard.** `start-shell.ps1` refuses a second start, a double-clicked exe does not. No code signing,
  no installer, no global shortcut, no double-click open (the spec says double-click; the brief said click, built as click).
  The server URL has no UI yet (edit `shell-settings.json`; pairing is a later task). A loopback http server also lets the text
  window move between `localhost`, `127.0.0.1` and `[::1]` on the same port (the API redirects `localhost` to `127.0.0.1`).
  rustfmt and clippy are not installed on this PC (not run).

- **Task 7 UI was never opened in a browser.** Only `ng build`, the Vitest specs (jsdom, pdf.js faked) and lint ran. The E2E (Task 8) must check: the pdf.js worker starts under the unchanged CSP (it is a bundled same-origin module worker `worker-<hash>.js`, so `script-src 'self'` covers it; no CSP change was made), pdf.js draws the embedded LibreOffice fonts under `font-src 'self'` (FontFace from bytes; fallback if the console shows CSP errors: `disableFontFace: true` in `PdfRendererService`), no console CSP violations, the download after a release starts, and the page layout in light and dark.
- **Task 7 notes for the E2E session:** the settings test button tests the stored settings, not unsaved field values; after a revision the preview waits for the previous pdf.js document to be destroyed (one shared worker port) — check that the second round shows its preview; the sign-in photo has no recorded licence (see `docs/distill-divergences.md`). `dotnet test` stays green (268) with the built UI in `wwwroot`.
- **The UI build output is not committed.** `Klacks.Pennino.Api/wwwroot/` is in `.gitignore`; the start script of Task 8 must run `npm ci` (first time) and `npm run build` in `Klacks.Pennino.Ui` when `wwwroot/index.html` is missing. Use the arm64 Node (`C:\Program Files\nodejs`, v24) on this PC.
- **`.mjs` is not served by the API.** ASP.NET Core's static files know no `.mjs` content type (checked in the 10.0.13 shared framework), so the pdf.js worker is bundled by Angular as `.js` instead of being copied from `pdfjs-dist`.
- **UI decisions of Task 7:** the sender is remembered in localStorage (`pennino.sender`, only the sender); the sign-out has no confirm dialog (it ends only this browser's session); a revision of a verbatim order is prefilled with the current body, of a model order it starts empty; only light and dark themes are offered (the other Distill themes stay in `color-themes.scss`, unused); nav icons are FontAwesome, not Distill's icon components; the help page has its texts in the language files instead of `Knowledge/*.md` (the plan named the Knowledge files; the brief asked for i18n).

- **Tasks 3 and 4 are one commit**: the registration (`DocumentServicesSetup`) and the sample writer use both, so a Task-3-only
  state was never built on its own.
- **Window-envelope position is approximate.** Sender top right, recipient left with spacing (not a positioned frame). The
  recipient starts about 5 cm from the top edge and moves down with every extra sender line; this was not measured
  against a real C5/DL window envelope. Swiss envelopes
  have the window left or right; the owner should say which one he uses.
- **The `LibreOffice` tests run in every `dotnet test`** (about 15 s; skipped via `Assert.Ignore` when soffice is missing).
  The first run after a fresh profile takes about 11 s.
- **Fonts:** Calibri is set in the document; on a machine without Calibri LibreOffice substitutes (Carlito, metric-compatible),
  so the preview can differ slightly from Word. The UI must say "preview is not Word" (Task 7).
- **Numbered lines in text:** a line `<number>. ` never interrupts an open paragraph (a wrapped "31. Dezember 2026" stays
  text), and a numbered list keeps the number of its first item. A paragraph that *starts* with "16. Dezember …" still becomes
  a list starting at 16 (the number is kept, the indent changes); `16\. Dezember` escapes it. The model prompt of Task 6
  mentions the escape (`Knowledge/compose-letter.md`).
- **Preview failure handling:** `PreviewConversionException` (missing soffice, timeout, no PDF written) is caught by the draft
  pipeline (Task 5): the draft is made without preview (`previewAvailable: false`) and can still be released and downloaded.

- **No sign-in brake.** Distill's persistent throttle (auth_throttle, sign-in log) was not copied. A wrong password is only
  answered 401. This is acceptable while the API binds to loopback only, but it needs a brake before any server deployment.
- **No session sweep.** Ended `owner_session` rows are never deleted (Distill has `OwnerSessionSweeper`). They are harmless
  in local use.
- **`appsettings.Development.json` holds the connection string.** Without `ASPNETCORE_ENVIRONMENT=Development` the API
  refuses to start ("connection string is empty"). The start script of Task 8 must set the environment or pass
  `--ConnectionStrings:Default=...`. The same holds for `dotnet ef`: from `Klacks.Pennino.Api` run
  `ASPNETCORE_ENVIRONMENT=Development dotnet ef migrations add <Name> --no-build --output-dir Infrastructure/Persistence/Migrations`
  (after a `dotnet build`).
- **`dotnet-ef` 10.0.5 is older than the runtime 10.0.15.** It only warns, and the migration was generated fine.
- **No real model call was made.** The LLM path is tested only against fakes and a closed local port. The prompt, the answer
  format and the Swiss spelling rule are unverified against DeepSeek or a local model. Run
  `dotnet test --filter "Category=LiveLlm"` with `PENNINO_TEST_LLM_KEY` set (DeepSeek) before relying on it.
- **A failed model call fails the request** (502 `modelFailed`, nothing stored) instead of falling back to a verbatim draft: for a
  model order the owner's text is an instruction, so a verbatim letter of it would be wrong. Only an unreadable or truncated answer
  falls back (with `composeWarning`). Decision of this task, not in the plan.
- **Form values win over model values** for subject, salutation and closing; the model fills only empty ones. Decision of this task.
- **The order text, the recipient and the form fields go to the model in clear** (no pseudonymisation, as decided for tonight). The UI
  must say so next to the "let the model write" switch.
- **No private-network guard on the LLM client.** Any http/https URL is accepted, local ones on purpose. Fine for the loopback-only
  local mode; before a server deployment the Distill guard (approvals of private destinations) is needed.
- **A key over plain http travels in clear.** `http://` is accepted for local models; a LAN host on http gets the key (if one
  is stored) unencrypted on the wire. Local models usually need no key.
- **A missing key keeps the stored one only for the same scheme, host and port.** Changing the host without a new key drops the
  key (so it never goes to a host it was not entered for); the UI should ask for the key again when the host changes.
- **Deviations from the brief in Task 6:** an extra `DELETE api/settings/llm`; preset URLs are stored with a trailing slash
  (`https://api.deepseek.com/`); the default models `gpt-4.1-mini` (OpenAI) and `llama3.1` (local) are my choice and unverified; a
  whitespace-only key removes the key like `""`; no `GET api/drafts` list route (SessionApiTests rely on its 404).
- **Two migrations now:** `Orders` (Task 5) and `LlmSettings` (Task 6). Both apply at start (`Database.MigrateAsync` in `Program.cs`).
- **Discarded and superseded drafts keep their files on disk** (Word and PDF in `Files:Root`). Nothing deletes them yet.
- **Order creation is synchronous**: the request waits for compose, render and preview (about 2 s; up to about 11 s for the first
  preview after a start; plus the model call, up to 120 s). The UI needs a busy state.
- **`Letter:Place` is now a default**: the order's `place` field wins when it is not blank (`LetterContent.Place`, new).
- The smoke run created the local dev database `pennino` (empty owner, migrated). Tests use only `pennino_test`.

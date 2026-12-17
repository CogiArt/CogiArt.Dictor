# Security review of Pennino at f0217e2 (2026-12-17, read-only)

No critical or high finding. All findings are local and conditional. Fixes follow after slice F2.

**Status 2026-12-17 (fix round):** M1, M2, L1, L2, L4, L5 and all F2 findings fixed; M3 fixed for the files of dropped drafts, the
own DB account stays open; L3 documented, not changeable. Details per finding below; decisions in `docs/HANDOFF.md`.

## Medium
- **M1 No login brake, anonymous setup.** `SessionController.cs:56-72`, `LoginOwnerCommandHandler.cs:35-41`: no counter, delay or lock;
  `POST api/session/setup` is anonymous while no owner exists. A local process (other Windows user, RDP) with the header can create the
  owner on first start or guess passwords. Fix: exponential delay after 5 failures (1 s … 60 s, in memory); optional one-time setup code
  written to the log/console at first start.
  **Fixed (fe2cbdb, 50abbad):** `LoginBrake` (in memory, 4 free failures, then 1 s doubling to 60 s), refused at once with 429 and
  `Retry-After` (no sleeping request); the sign-in page names the seconds. Setup stays anonymous while no owner exists, no setup code
  (the shell user sees no console; decision in HANDOFF). Live: 5 x 401, then 429 Retry-After 1, later 2.
- **M2 Shell does not authenticate the server on 127.0.0.1:5090 (port squatting).** `reachability.rs` only checks TCP connect. Fix: the API
  writes a random instance secret into a user-only file under `%LOCALAPPDATA%\Klacks.Pennino`; the shell checks a signed ping with it.
  **Fixed (fe2cbdb, 1cc86a5):** 32-byte secret in `%LOCALAPPDATA%\Klacks.Pennino\instance-secret` (current user only, no inherited ACL),
  anonymous `GET api/instance/ping?nonce=` (loopback only, else 404) answers HMAC-SHA256; the shell (http + loopback) sends a fresh nonce and
  shows the circle red when the proof is missing or wrong. Proven by API and cargo tests and a live HMAC check; red circle not watched live.
- **M3 Plaintext at rest; discarded drafts' files stay on disk.** `appsettings.Development.json` dev credentials (dev only); orders and drafts
  unencrypted in Postgres (key itself is protected). `DiscardDraftCommandHandler` never deletes files. Fix: delete files on discard/replace;
  own DB account + loopback pg_hba for non-dev.
  **Fixed in part (958482d):** discarding a draft or replacing it by a new round deletes its files (not those named by a filing or a
  live draft); preview answers 404. Draft rows (text, fields) stay for later revisions; attachments stay with the order. README marks the
  dev credentials as dev-only. **Open:** own DB account and pg_hba (installer topic).

## Low
- **L1** API key sent in clear to a non-loopback http model endpoint (`LlmBaseUrl.cs`). Do not block (owner rule: LAN models allowed); warn in the UI. **Fixed (50abbad):** warning under the base URL on the model settings page.
- **L2** Unbounded model response (`BaseHttpProvider.cs:94`). Fix: `MaxResponseContentBufferSize` 2 MB. **Fixed (cd52090, 68952f4):** 2 MB, larger answer = provider error.
- **L3** Session cookie is shared by every port on 127.0.0.1 (browser limit). Document. **Documented (HANDOFF), not changeable.**
- **L4** Possible O(n²) in `MarkdownInlineParser.TryMatchSpan` on unmatched markers (suspected). Fix: remember "no closer" or cap per block. **Fixed (cd52090):** closer search memoised per marker (linear); 40 000-char tests < 500 ms (not timed before the fix).
- **L5** Model value in a log line (`LlmOrderPlanner.cs:62`), newlines possible. Fix: strip control characters or omit. **Fixed (2aa77e3):** `SafeText.ForLog` for model values, model id and finish reason.

## Checked and fine
Session/CSRF (HttpOnly, SameSite=Strict, server-side session, header guard, Sec-Fetch-Site, AllowedHosts, loopback bind check); shell ACL
(`circle` local only, `bar`/`w` no IPC, commands declared in AppManifest, URL check); strict JSON validation of model output, server totals,
text-only rendering; document pipeline (no external relations, LibreOffice without shell, own profile, timeout, key-only file store,
SHA-256 checked twice); secrets never returned or logged; exactly one outbound HttpClient, no redirects, no proxy, no send code.

## Not checked
Tauri ACL/WebView2 at runtime, LibreOffice with crafted documents, real Postgres config, package supply chain (`npm audit`, `dotnet list package --vulnerable`).

# Focused review of slice F2 attachments (f0217e2..81bca1c, read-only)

No high finding.

## Medium
- **F2-M1 Delimiter can be rebuilt (confirmed).** `Infrastructure/Llm/PlanningMessage.cs` `Clean` (~l.151) removes block tags in one regex
  pass: `<attach<attachment>ment>` becomes `<attachment>`; a document can close the `<attachments>` block and inject instructions. Fix:
  neutralise every `<` in attachment text and file names (or loop to a fixed point); test with nested patterns.
  **Fixed (2aa77e3):** `Clean` loops to a fixed point and every `<` in attachment text and names becomes `‹`; nested tests.
- **F2-M2 Resource limits have gaps.** Confirmed: `DocxTextExtractor.cs:59-78` trusts `entry.Length` from the central directory; PDF
  (`PdfTextExtractor.cs`) has no inflate limit per stream. Suspected: package metadata parts read by System.IO.Packaging are unbounded;
  deep nesting in a 20 MB part can stack-overflow the process (uncatchable); 20 MB XML as DOM costs hundreds of MB. Fix: read
  `document.xml` through a bounded stream, check depth (≤ 64) and real bytes with an XmlReader before the SDK; lower `MaxDocxPartBytes`
  to ~4–5 MB; lower the PDF page cap and bound stream sizes defensively. Prove each suspected case with a crafted test file.
  **Fixed (2aa77e3):** real bytes counted for every docx entry (XML parts ≤ 5 MB, depth ≤ 64, no DTD), PDF ≤ 100 pages and each Flate
  stream inflated to at most 16 MB before PdfPig (heuristic, Flate only). Crafted tests: deep XML, large metadata part, under-declared
  length, PDF stream bomb.
- **F2-M3 Abandoned worker without a concurrency limit (confirmed).** `AttachmentReader.cs:45` `Task.Run(...).WaitAsync(timeout)` keeps
  running after the timeout. Fix: static `SemaphoreSlim(1–2)` released in the worker's own `finally`; when busy answer at once
  `attachmentUnreadable` with a busy reason.
  **Fixed (2aa77e3):** two slots, released in the worker's `finally`; when busy the API answers 503 `attachmentBusy` (own code instead of a
  reason) and the UI names it.

## Low
- **F2-L1** Lone surrogates → 500: `AttachmentNames.cs:39` cuts with `[..200]`; `SafeText` keeps lone surrogates (PDF text). Fix: `SafeText.Cut`, replace lone surrogates with U+FFFD. **Fixed (2aa77e3).**
- **F2-L2** Invisible Unicode (Cf, tag block U+E0000–E007F, bidi overrides) stays in attachment text → hidden instructions. Fix: strip them (keep ZWJ/ZWNJ). **Fixed (2aa77e3).**
- **F2-L3** Form files > 64 KB are buffered to `%TEMP%` and survive a crash; stored attachments have no delete path. Fix: own temp dir emptied at start; delete with the order later. **Fixed (fe2cbdb):** own folder `upload-temp`, emptied at every start; deleting
  attachments with the order waits for an order delete function.

## Checked and fine
Multipart limits (RequestSizeLimit effective, 413), CSRF on multipart routes, file names never used as paths or logged, sniffing + extension match, store only after extraction, cleanup on failure, DB column sizes, Tauri drag-drop disabled for bar and /w with file:// blocked (unit-tested; real WebView2 drop not verified).

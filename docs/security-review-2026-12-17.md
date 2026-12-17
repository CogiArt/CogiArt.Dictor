# Security review of Pennino at f0217e2 (2026-12-17, read-only)

No critical or high finding. All findings are local and conditional. Fixes follow after slice F2.

## Medium
- **M1 No login brake, anonymous setup.** `SessionController.cs:56-72`, `LoginOwnerCommandHandler.cs:35-41`: no counter, delay or lock;
  `POST api/session/setup` is anonymous while no owner exists. A local process (other Windows user, RDP) with the header can create the
  owner on first start or guess passwords. Fix: exponential delay after 5 failures (1 s … 60 s, in memory); optional one-time setup code
  written to the log/console at first start.
- **M2 Shell does not authenticate the server on 127.0.0.1:5090 (port squatting).** `reachability.rs` only checks TCP connect. Fix: the API
  writes a random instance secret into a user-only file under `%LOCALAPPDATA%\Klacks.Pennino`; the shell checks a signed ping with it.
- **M3 Plaintext at rest; discarded drafts' files stay on disk.** `appsettings.Development.json` dev credentials (dev only); orders and drafts
  unencrypted in Postgres (key itself is protected). `DiscardDraftCommandHandler` never deletes files. Fix: delete files on discard/replace;
  own DB account + loopback pg_hba for non-dev.

## Low
- **L1** API key sent in clear to a non-loopback http model endpoint (`LlmBaseUrl.cs`). Do not block (owner rule: LAN models allowed); warn in the UI.
- **L2** Unbounded model response (`BaseHttpProvider.cs:94`). Fix: `MaxResponseContentBufferSize` 2 MB.
- **L3** Session cookie is shared by every port on 127.0.0.1 (browser limit). Document.
- **L4** Possible O(n²) in `MarkdownInlineParser.TryMatchSpan` on unmatched markers (suspected). Fix: remember "no closer" or cap per block.
- **L5** Model value in a log line (`LlmOrderPlanner.cs:62`), newlines possible. Fix: strip control characters or omit.

## Checked and fine
Session/CSRF (HttpOnly, SameSite=Strict, server-side session, header guard, Sec-Fetch-Site, AllowedHosts, loopback bind check); shell ACL
(`circle` local only, `bar`/`w` no IPC, commands declared in AppManifest, URL check); strict JSON validation of model output, server totals,
text-only rendering; document pipeline (no external relations, LibreOffice without shell, own profile, timeout, key-only file store,
SHA-256 checked twice); secrets never returned or logged; exactly one outbound HttpClient, no redirects, no proxy, no send code.

## Not checked
Tauri ACL/WebView2 at runtime, LibreOffice with crafted documents, real Postgres config, package supply chain (`npm audit`, `dotnet list package --vulnerable`).

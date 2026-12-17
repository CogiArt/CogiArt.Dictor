# Decisions of the night 2026-12-16/17 (Claude + Fable, under the owner's delegation)

Owner, 2026-12-16 evening: "Überrasche mich morgen mit einer tollen App. Bei Fragen dich mit Fable austauschen. Du entscheidest
zusammen mit Fable alle Fragen, die noch auftauchen, in meinem Sinne. Und nach Gutdünken."

## Scope

- Tonight builds **P1 locally** (sign in, order, Word letter from a template, validator, preview, release bound to SHA-256,
  download). Extras only after P1 is green: formatting catalogue, more templates and PDF download, copy-window text draft,
  `.eml` mail draft download.
- **Deviation from Z11 (Dodi handover first):** not possible tonight. It needs changes in Klacks.Distill (off limits), real
  mailbox credentials (none available) and local speech recognition (about 1.45 GB RAM on a shared 16 GB PC).
- **Local mode on Windows** is a dev run only; the design's target remains the server. Nothing is deployed, no DNS, no Caddy.
- Not built tonight: assistant tool loop, SSE, passkeys/TOTP, pseudonymisation (the UI says the order text goes to the
  configured model in clear).

## Technical decisions

- Login: password, server-side session row, HttpOnly cookie `pennino_session`, no second factor. Acceptable only because the
  API binds to loopback; it refuses to start on any other binding.
- Text pipeline: one Markdown dialect for typed text and model output (not JSON blocks), parsed by Markdig or an own parser.
- Documents: Open XML SDK (MIT) on an embedded `.docx` template with named styles and content controls; OpenXmlValidator gate.
  DocxTemplater not used tonight (license/fit unverified, U1).
- Preview: LibreOffice headless to PDF, displayed with pdf.js on a canvas (the copied CSP blocks embedded PDF; canvas is
  testable). Fallback: no preview, download only, clearly flagged.
- LLM: one non-streaming call, no tools; without a configured model the verbatim composer makes the app fully usable.
- No assistant skill "explain Pennino": a static help page from `Knowledge/*.md`.
- Git: local repository `C:\SourceCode\Klacks.Pennino`, commits on `main`. No GitHub repository created and no push tonight:
  name and visibility (Z4) are confirmed by the owner in the morning.
- Distill copy: selective (mediator, security helpers, middleware, LLM provider closure), every file listed in
  `docs/distill-divergences.md` with Distill commit `ae4deec6` (Z6).

## Libraries and document details (Tasks 3 and 4)

- **DocumentFormat.OpenXml 3.1.1**: license MIT (nuspec `<license type="expression">MIT</license>`), depends on
  DocumentFormat.OpenXml.Framework 3.1.1 (MIT, same check) and System.IO.Packaging (MIT, part of .NET). Added to the package
  allow-list of `NoSendCodeGuardTests`.
- **Markdig not used** (deviation from the plan's tech stack): the dialect is small and `__x__` is bold in CommonMark but
  underline in Pennino, so Markdig would need remapping and fallbacks for every node it knows and we do not. An own parser
  (`MarkdownBlockParser`, `MarkdownInlineParser`, `MarkdownTableRows`) with 40+ tests is simpler; no extra dependency.
- **No embedded template file** tonight: the letter layout is built in code (`WordStyleSheet`, `WordLayout`). A checked-in
  `letter-de.docx` can replace it later.
- **Determinism**: fixed relationship ids for all parts, `docProps/core.xml` written by hand (no author, title = subject,
  created/modified from the injected clock in UTC), zip entries rewritten with a fixed timestamp. The date line uses the local
  date (`TimeProvider.GetLocalNow`), formatted `d. MMMM yyyy` in culture `de-CH`.
- **LibreOffice** (MPL-2.0) is not shipped or linked, only started as an external program for the preview.

## Safety for the unattended build

One build at a time; only databases `pennino` and `pennino_test`; the LLM key only through the settings route, stored
encrypted, never in tests, logs or Git; LibreOffice with its own profile, only its own process tree is killed.

## Desktop shell

- 2026-12-17 owner: Tauri confirmed over .NET/WebView2 (Mac/Linux later); circle comes first.
- Build choices of the first shell: tauri 2.13.1 (stable v2); no plugins registered (the opener crate is only called from
  Rust, so the remote page sees no plugin command); own JSON settings file instead of `tauri-plugin-window-state` (that plugin
  would also restore the text window, which must open beside the circle); circle page in plain TypeScript without a bundler,
  calling the two shell commands through `__TAURI_INTERNALS__` (no `withGlobalTauri`); GUI subsystem also in debug builds (no
  console window); `bundle.active: false` (no installer download).

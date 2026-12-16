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

## Safety for the unattended build

One build at a time; only databases `pennino` and `pennino_test`; the LLM key only through the settings route, stored
encrypted, never in tests, logs or Git; LibreOffice with its own profile, only its own process tree is killed.

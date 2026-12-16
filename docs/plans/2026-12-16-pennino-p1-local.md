# Pennino P1 (local) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or
> superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A locally running Pennino: the owner signs in, types (or pastes) an order, gets a Word letter from a template,
sees a page preview, releases it bound to its SHA-256 and downloads exactly the released bytes. Nothing is ever sent.

**Architecture:** One .NET 10 API process on `http://127.0.0.1:5090` that also serves the built Angular UI. Clean
Architecture layers (Presentation, Application, Domain, Infrastructure) and the custom mediator copied from Klacks.Distill
at `ae4deec6` (every copied file listed in `docs/distill-divergences.md`). PostgreSQL database `pennino` (tests:
`pennino_test`) on `localhost:5434`. Documents with Open XML SDK on an embedded template; preview by LibreOffice headless
(`soffice --convert-to pdf`) shown with pdf.js; text either verbatim (Markdown dialect) or via one LLM call.

**Tech Stack:** .NET 10, EF Core + Npgsql, DocumentFormat.OpenXml 3.x, Markdig, NUnit + Shouldly, Angular (version as in
Distill) with Signals, pdfjs-dist, LibreOffice 7+/24+ headless.

**Spec:** `C:\SourceCode\docs\superpowers\specs\2026-12-16-pennino-design.md` (German). Tonight's decisions:
`docs/decisions-2026-12-16-night.md`. Progress and hand-off: `docs/HANDOFF.md` (updated after every task).

## Global rules (every task)

- First line of every `.cs`/`.ts` file: `// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only`,
  then a blank line, then an English summary doc comment (what the file does, key parameters). Interfaces with only
  signatures, enums, models with only properties, tests: no summary needed.
- One top-level type per file, file name = type name. No code comments except very important ones. No magic strings or
  numbers (constants). English for all code text, error messages and docs; UI texts via i18n (de + en).
- Never: SMTP, IMAP, MailKit, Telegram/Slack clients, `Process.Start` outside the preview converter, `HttpClient`
  outside the LLM code, binding other than loopback, a database whose name does not start with `pennino`.
- Never touch `C:\SourceCode\Klacks.Distill` (read-only source for copies). Do not copy its `UserSecretsId`. Cookie name
  `pennino_session`, claim `pennino:sid`, Data Protection `ApplicationName` `Klacks.Pennino`, key ring
  `%LOCALAPPDATA%\Klacks.Pennino\keyring`, files `%LOCALAPPDATA%\Klacks.Pennino\files`.
- RAM: one build at a time; `dotnet build-server shutdown` after builds; kill only processes you started.
- Each task ends with green tests for what it touched and a commit on `main` (no branches), message ending with
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Update `docs/HANDOFF.md` (done / next / open issues).

## File structure (target)

```
Klacks.Pennino/
  Klacks.Pennino.slnx
  LICENSE  README.md  .gitignore
  docs/ HANDOFF.md  decisions-2026-12-16-night.md  distill-divergences.md  plans/
  Klacks.Pennino.Api/
    Program.cs  appsettings.json  appsettings.Development.json
    Domain/ Constants/ Models/ (OwnerAccount, OwnerSession, Order, OrderMessage, Draft, DraftFile, Filing,
            LlmProviderSetting, LlmModelSetting, DocumentBlock types) Interfaces/
    Application/ Commands/ Queries/ Handlers/ Services/ (OrderService, DraftReleaseService, ContentPipeline)
                 Interfaces/ (IContentComposer, IDraftStore, IPreviewConverter, IDocumentRenderer, IFileStore)
    Infrastructure/ Mediator/ (copied) Persistence/ (PenninoDbContext, Migrations, Repositories)
                    Documents/ (MarkdownBlockParser, WordLetterRenderer, OpenXmlValidationGate, Templates/*.docx)
                    Preview/ (LibreOfficePreviewConverter) Llm/ (copied provider closure + LlmComposer)
                    Security/ (copied hasher, secret protector, DataProtectionSetup) Files/ (LocalFileStore)
    Presentation/ Controllers/ Middleware/ (RequestGuard, SecurityHeaders) Security/ (cookie auth) Hosting/
    Knowledge/ *.md (static help)
  Klacks.Pennino.Tests/ Architecture/ Integration/ Documents/ Application/
  Klacks.Pennino.Ui/ (Angular, built into Api wwwroot)
```

## Tasks

### Task 1: Repository skeleton and Distill-base copy
**Files:** solution, Api csproj (no UserSecretsId), Tests csproj, copied mediator, security helpers, middleware, constants
(list in decisions §4), `docs/distill-divergences.md` listing every copied file with source path and `ae4deec6`.
- [ ] Copy files, rename namespaces `Klacks.Distill.*` → `Klacks.Pennino.*`, cut MCP/Vault/internet branches.
- [ ] Program.cs: Kestrel only on `127.0.0.1:5090`; refuse start on non-loopback URL; refuse start when the DB name in
      `ConnectionStrings:Default` does not start with `pennino`.
- [ ] Tests: `CopyrightHeaderGuardTests`, `OneTypePerFileGuardTests`, `NoSendCodeGuardTests` (forbidden tokens: `SmtpClient`,
      `MailKit`, `ImapClient`, `SendMessage`, `sendMessage`, `WTelegram`, `SlackNet`, `System.Net.Mail`; PackageReference
      allow-list), `LocalBindingGuardTests`, `DatabaseNameGuardTests`, `ProcessStartGuardTests`, `OutboundHttpGuardTests`.
- [ ] `dotnet build`, `dotnet test` green; commit "chore: skeleton from Distill base".

### Task 2: Persistence and owner session (local mode)
**Files:** Domain models OwnerAccount/OwnerSession, `PenninoDbContext`, repositories, first migration, `SessionController`
(`GET api/session`, `POST api/session/setup`, `POST api/session/login`, `POST api/session/logout`), cookie auth setup,
`RequestGuardMiddleware` (`X-Pennino-Request: 1` on every write, same-origin), `AnonymousEndpointGuardTests`.
- [ ] Integration tests against `pennino_test` (created/migrated by fixture): setup once (409 second time), login wrong
      password 401, login ok sets `pennino_session` HttpOnly SameSite=Strict, protected route 401 without session,
      POST without header 403 (A1, A8).
- [ ] Commit.

### Task 3: Document pipeline (no web)
**Files:** `MarkdownBlockParser` (dialect: `#`/`##`/`###` headings, `**bold**`, `*italic*`, `__underline__`, `-`/`1.` lists,
pipe tables, `---pagebreak---`, paragraphs), block model, `WordLetterRenderer` (embedded `letter-de.docx` built in code once by
a generator test helper or checked in; named styles; content controls for Sender, Recipient, Date, Subject, Salutation,
Closing), `OpenXmlValidationGate` (OpenXmlValidator, 0 errors or exception).
- [ ] Golden tests: each formatting element produces the expected OpenXML (bold run has `w:b`, list has `w:numPr`, table has
      `w:tbl`, page break `w:br w:type=page`), fields filled, validator 0 errors, deterministic bytes for same input except
      core properties timestamps (set them from an injected clock).
- [ ] Commit.

### Task 4: Preview converter
**Files:** `IPreviewConverter`, `LibreOfficePreviewConverter` (path from config, default
`C:\Program Files\LibreOffice\program\soffice.exe`; own profile `-env:UserInstallation=file:///%LOCALAPPDATA%/Klacks.Pennino/lo-profile`;
`--headless --norestore --convert-to pdf --outdir <tmp>`; SemaphoreSlim(1); 60 s timeout; kill own process tree on timeout).
- [ ] Spike test (category `LibreOffice`, skipped when soffice missing): a rendered letter converts to a PDF starting with
      `%PDF`. If conversion fails on this PC: record in HANDOFF and fall back to "no preview, download only" path flagged in UI.
- [ ] Commit.

### Task 5: Orders, drafts, release, filing
**Files:** Order/OrderMessage/Draft/DraftFile/Filing models + migration, `IContentComposer` with `VerbatimComposer`,
`OrderService` (create order → compose → render → validate → store draft bytes + SHA-256 → preview PDF), `IDraftStore`,
`DraftReleaseService` (only used by release route: compare given hash with stored hash, else 409; copy stored bytes into
filing; never regenerate), `LocalFileStore`, controllers `OrdersController`, `DraftsController`
(`GET api/drafts/{id}`, `GET api/drafts/{id}/preview.pdf`, `POST api/drafts/{id}/release {sha256}`,
`POST api/drafts/{id}/discard`, `POST api/orders/{id}/messages` = revise → new draft, old draft superseded),
`FilingsController` (`GET api/filings`, `GET api/filings/{id}/download`), `api/templates`.
- [ ] Integration tests A2–A7, A9 (restart = new factory on same DB), `ReleaseAccessGuardTests`.
- [ ] Commit.

### Task 6: LLM settings and LlmComposer
**Files:** copied provider closure (decisions §4), `LlmSettingsController` (`GET/PUT api/settings/llm`, `POST api/settings/llm/test`),
key stored encrypted via Data Protection, never returned; `LlmComposer` (one non-streaming call, system prompt in
`Knowledge/compose-letter.md`, answer = header lines `Subject:`/`Salutation:`/`Closing:` + Markdown body, lenient parse,
fallback to verbatim with a warning on parse failure). Order flag `useModel`; 409 `noModel` when none configured.
- [ ] Unit tests with a fake provider; no network in tests.
- [ ] Commit.

### Task 7: Angular UI
**Files:** copied styles/tokens, i18n loader (de, en), request interceptor (adds `X-Pennino-Request`), session service +
guards, shell/nav/header (cut), screens: Setup, Login, New order (text, template, recipient, subject, switch "let the model
write" disabled without model + hint that the text goes to the model in clear), Draft card (pdf.js canvas preview of page 1..n,
short hash, "preview is not Word", icons Release/Revise/Discard), Drafts list, Filed list (download), Settings (model,
language, theme), static Help (Knowledge md). Build output into `Klacks.Pennino.Api/wwwroot`.
- [ ] Guard specs: copyright header, one class per file; unit specs for session service and draft card.
- [ ] `ng build` once; commit.

### Task 8: End-to-end in Chrome and run script
- [ ] `scripts/start-pennino.ps1` (build UI if missing, start API, poll `/health`), `scripts/stop-pennino.ps1` (own PID file).
- [ ] Drive A1–A9 in a new Chrome tab (claude-in-chrome), record a GIF, run OpenXmlValidator on the downloaded file,
      compare SHA-256. Record results in HANDOFF.
- [ ] README (de/en short: what Pennino is, how to start, what it never does). Commit.

### Task 9 (extras, only after Task 8 green): formatting catalogue extension, DIN 5008 and note templates, PDF download,
copy-window text draft, `.eml` mail draft download (MimeKit only, flagged unverified). One commit per extra.

## Self-review
Spec coverage for P1 (design §8 P1): order → Word from template → preview → approval → download: Tasks 3–7; guards (design §4):
Tasks 1, 2, 5; Distill copy + divergence list (Z6): Task 1; Knowledge/help (Klacksy rule equivalent): Task 7. Deviations from
the design are recorded in `docs/decisions-2026-12-16-night.md`.

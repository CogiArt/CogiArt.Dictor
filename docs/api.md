# Dictor API contract

Base: `http://127.0.0.1:5090`. JSON in camelCase; enums are strings with their C# names (`"AwaitingRelease"`, `"Verbatim"`).
Times are UTC ISO 8601 (`2026-12-16T22:57:07.123Z`). Ids are GUIDs.

## Rules for every route below

- **Session**: every route except the anonymous `api/session*` routes and `/mcp` needs the owner session cookie (`dictor_session`, Auth area of CogiArt.Common). Without it: `401`,
  empty body, never a redirect. An MCP token (`Authorization: Bearer dictor_mcp_…`) is accepted **only** on `POST /mcp` and opens
  no other route; the cookie in turn never opens `/mcp`. See "External AI tools (MCP)".
- **Writes** (`POST`, `PUT`, `DELETE`) need the header `X-Dictor-Request: 1`. Without it, or when the browser marks the request
  cross-site (`Sec-Fetch-Site: cross-site`): `403`, empty body. **One exception:** a `POST` to exactly `/mcp` (ordinal; `/MCP`,
  `/mcp/`, `//mcp` are not exempt) needs no header, because MCP clients send none; the cross-site rule stays, and a request to an
  MCP path with an `Origin` header is `403` (a browser always sends `Origin` on a POST, MCP clients never do).
- **Origin rule of CogiArt.Common (Local mode, since 2026-12-18):** a write that carries the session cookie and no `Origin`, or an
  `Origin` other than the page's own address (`http://127.0.0.1:5090`, also `http://localhost:5090`), is `403` before Dictor's own
  checks. Host names other than `localhost`, `127.0.0.1` and `[::1]` are `400`. No `tauri://` origin is allowed: the shell's windows
  write from `http://127.0.0.1:5090` or not at all.
- **Refusals** carry `{"code": "<code>"}` with these statuses:

| Code | Status | Meaning |
|---|---|---|
| `notFound` | 404 | Unknown order or draft (on commands; plain GETs answer an empty 404) |
| `unknownTemplate` | 400 | `templateKey` is not one of `GET api/templates` |
| `emptyText` | 400 | The owner's text is empty or blank |
| `hashMismatch` | 409 | The `sha256` sent with a release is not the hash of the draft's file bytes |
| `notReleasable` | 409 | The draft is not `AwaitingRelease` (superseded, discarded, already released) |
| `notDiscardable` | 409 | The draft is not `AwaitingRelease` |
| `orderReleased` | 409 | The order is released; it takes no further round |
| `roundConflict` | 409 | Another revision of the same order was stored first, or the latest draft changed while the round was written (placeholders filled in, discarded); nothing of the round is stored; reload and try again |
| `noModel` | 409 | A model order (`verbatim: false`) and no usable model for the task `writing` (nor a default model); nothing was stored |
| `modelFailed` | 502 | The model call failed; `reason` is the failure kind (below); nothing was stored |
| `invalidLanguage` | 400 | Owner details: `language` is not one of the offered document languages (`de`, `en`, `fr`, `it`) |
| `invalidCountry` | 400 | Owner details: `country` is not one of the offered countries (`countries` of the GET) |
| `attachmentType` | 400 | An attachment is not PDF, DOCX, TXT or MD, or its content does not match its extension (`reason`: file name) |
| `attachmentTooLarge` | 400 | An attachment is over 10 MB, or a DOCX unpacks beyond the limits (`reason`: file name) |
| `tooManyAttachments` | 400 | More than 5 files in one message |
| `attachmentUnreadable` | 400 | Damaged, encrypted, not text, or extraction over 10 s (`reason`: file name) |
| `attachmentEmpty` | 400 | No text at all, for example a scanned PDF without text layer (`reason`: file name) |
| `attachmentsNeedModel` | 400 | Files sent with a verbatim order or to a verbatim order (there is no model call to give them to) |
| `senderUnavailable` | 409 | Placeholders and a new round: the sender, place or signature of the letter came from the house, which no longer gives it (unreachable, unlinked or deleted); nothing is replaced and no new draft is made |
| `notFillable` | 409 | Placeholders: the draft is not `AwaitingRelease`, or it changed between reading and storing (reload) |
| `placeholderValueInvalid` | 400 | Placeholders: no values, a placeholder that is not open in the draft, more than 50 values, a value that is blank, longer than 200 characters, has a line break, a control character, an invisible or bidi character (`SafeText`) or a placeholder of its own, or a field over its limit after the fill (sheet name rules, slide text lengths) |
| `insertedValues` | 409 | MCP `revise_draft` only: the latest draft of the order (any state) holds values the owner typed in for placeholders; `reason`: `draft contains owner-inserted values; revise in Dictor or start a new draft`. Nothing is read or sent to a model |
| `foreignOrder` | 409 | MCP `revise_draft` only: the order was not created with this token (started in the UI or by another token); `reason`: `only orders this token created can be revised; read it with get_draft, or start a new draft`. Nothing is read or sent to a model |
| `insertedValuesConfirm` | 409 | Owner revision of a model order whose latest draft holds inserted values, sent without `confirmInsertedValues: true`; nothing is sent to the model |
| `attachmentBusy` | 503 | Both extraction slots of the process are taken (a slow file is still being read); try again shortly (`reason`: file name) |

The refusal body is `{"code": "...", "reason": null}`; `reason` is the shown file name for the per-file attachment codes above, and
for `modelFailed` one of the failure kinds
`Unauthorized` (401/402/403, also a missing key), `NotFound` (wrong model name or URL), `RateLimited`, `Unreachable`, `Timeout`,
`ProviderError`, `EmptyAnswer`, `InvalidAnswer` (two answers in a row did not match the catalogue),
`UnknownCode` (the last answer held a code for a personal value that stands for nothing), `OwnValuesUnknown` (nothing was sent: the
connected house was never read since the start, so Dictor does not know what to replace for a model in the cloud). Dictor maps the fixed error texts
of the CogiArt.Common model clients to these kinds (`LlmFailureKinds`); a cancelled or over-120-s call is `Timeout`. A stored key that
can no longer be decrypted (for example after the key ring changed) makes the library skip that model, so the order answers `noModel`
instead of the former `KeyUnreadable`; enter the key again. The provider's own error text is never passed on.

- **Validation**: a text over 20000 characters or a field over 2000 characters is `400` with an ASP.NET `ProblemDetails` body
  (`{"title": ..., "errors": {...}}`), not `{"code"}`. A JSON order or revision body over 256 KB is `413`; a multipart body over
  51 MB (5 × 10 MB + 1 MB) is `413` too.

## Session and instance

Since 2026-12-18 (package P1 of the server-mode plan) all `api/session*` routes are the **Auth area of CogiArt.Common** (library
README section 11, route table there); Dictor's own session controller is gone. Dictor keeps the cookie name `dictor_session`;
the cookie scheme (`CogiArtCommonOwner`) and the session claim are the library's, so a browser signed in before the switch signs in
once more. In the local mode:

- `GET api/session` → `{"state": "SetupRequired"|"SignedOut"|"SignedIn", "passwordMinLength", "passwordMaxLength",
  "setupCodeRequired": false, "secondFactorRequired", "passkeysEnabled": false, "serverMode": false}`. `secondFactorRequired` is true
  only once the owner has set up an authenticator.
- `POST api/session/setup` `{"password"}` (anonymous while no owner exists, no setup code in the local mode) → `204` + cookie, `409`
  when an owner exists, `400` for a password outside 12–128 characters.
- `POST api/session/login` `{"password", "code"?, "recoveryCode"?}` → `204` (cookie set), `401` wrong password or code, `409` no owner
  yet, `400` when the owner has an authenticator and neither code is sent, **`429`** with `Retry-After: <seconds>` while the brake
  locks. The brake is **persistent** (table `auth_throttle`, survives a restart): 5 wrong attempts from one address within 15 min
  lock that address for 15 min; 10 on the whole password way within 24 h lock it for 15 min; locks are checked before the password is
  hashed. A successful sign-in clears the counters.
- `POST api/session/logout` (anonymous, always `204`), `POST api/session/events` (sign-in log, the newest 200 entries, and apart from them the newest 50 that matter), `POST api/session/step-up`,
  `GET api/session/second-factor`, `POST api/session/totp/enrolment`, `POST api/session/totp`, `POST api/session/totp/disable`,
  `POST api/session/recovery-codes`, `POST api/session/password`: as in the library README. The authenticator is optional in the local
  mode; the settings page has the section "Anmeldung und Sicherheit" (package P3: password change, the library's authenticator card,
  the sign-in log). `POST api/session/setup/code` and `setup/authenticator` answer `404` in the local mode.
- **Fresh sign-in:** the password change, every authenticator change (set up, confirm, remove, new recovery codes) and (since P3, `FreshSignInForMcpTokens = true`, the library
  default) `POST api/mcp/tokens` need a sign-in or step-up within the last 15 minutes, else `403` with `X-Kc-Fresh-Sign-In: required`.
  `POST api/session/step-up` `{ "password": "…", "code": "123456" }` (code only with an authenticator) renews it: `204`, wrong `422`,
  missing code `400`, brake `429`. `POST api/session/password` `{ "currentPassword": "…", "newPassword": "…" }` → `204` and every
  other session of the owner ends (this one stays), `422` wrong current password, `400` new password outside 12–128 characters.
- **Recovery restriction (P2):** a session opened with a recovery code may read and do normal work (`GET` routes, `POST api/orders`,
  `POST api/orders/{id}/messages`, `POST api/drafts/{id}/placeholders`, the library's allowed routes); everything else, in particular
  `POST api/drafts/{id}/release`, `POST api/drafts/{id}/discard`, `PUT api/settings/profile`, MCP token and LLM key changes, answers
  `403` with `X-Kc-Restricted: recovery` and no body. The allowed controller actions carry `[AllowRecoveryRestrictedSession]`;
  `RecoveryRestrictionApiTests` lists them.
- **Owner reset (command line, the API not running):** `CogiArt.Dictor.Api.exe --reset-owner` (first argument) only tells whether an
  owner exists; `--reset-owner --confirm` deletes the owner, its sessions, recovery codes, brake rows, MCP tokens and display
  preferences (cascade); orders, drafts, filings, the owner's details, the LLM settings and the security notices stay. The next start asks for the setup.
- `GET api/instance/ping?nonce=<64 hex>` (anonymous, loopback callers only, else `404`; a request with `X-Forwarded-For`, `Forwarded` or `X-Real-IP` counts as not loopback; malformed nonce `400`) →
  `{"proof": "<64 lower-case hex>"}` = HMAC-SHA256 of the nonce bytes under this start's instance secret. The API writes the secret
  (64 hex digits) at every start to the file `instance-secret` below the data root (`Dictor:DataRoot`, default
  `%LOCALAPPDATA%\CogiArt.Dictor`), with an access list for the current user only. The desktop shell uses it to tell the real Dictor
  from another program on the port. The ping and the file come from CogiArt.Common (`MapCogiArtCommonInstanceProof`); the server mode
  writes no file and answers `404`.
- `GET api/instance/busy` (anonymous, loopback callers only and no proxy header, else `404`) → `{"busy": true|false}`: true while a writing round runs
  (UI, bar or MCP job; counted around `OrderRoundService.RunAsync`). The shell asks it before it quits Dictor and asks the owner
  once only when it is true; no answer counts as not busy.
- `GET|HEAD health` (anonymous, outside `/api`, for the installer and Atrium) → `200` body `Healthy` while the database answers within
  5 s, else `503` body `Unhealthy`; nothing else in the body, `Cache-Control: no-store`; the database answer is reused for 2 s. Ask
  `http://127.0.0.1:5090/health` (`localhost` gets a 308 to the canonical address). Other methods get no health answer.

## Hosting and installation settings (2026-12-18)

Unset, every setting below keeps the development behaviour. Plan: `docs/plans/2026-12-18-windows-installer.md` (Atrium).

- **Windows service:** the API runs under the service control manager (`AddWindowsService`, content root = application folder only
  then). As a service it refuses to start without an absolute `Dictor:DataRoot`, without `Security:KeyRingCertificatePath`, or with a
  relative path setting or secrets folder; the message names the settings, never their values.
- **`Dictor:DataRoot`:** folder below which the key ring (`keyring`), the instance secret (`instance-secret`), the file store (`files`),
  the upload buffer (`upload-temp`), LibreOffice's profile (`lo-profile`) and the preview work folders (`preview-work`) live; default
  `%LOCALAPPDATA%\CogiArt.Dictor`. The specific settings `Security:KeyRingPath`, `Files:Root`,
  `Files:UploadTempRoot`, `Preview:ProfilePath`, `Preview:WorkPath` still win. Each conversion gets its own folder
  `dictor-preview-<32 hex>` below the work root, deleted afterwards (after LibreOffice's process tree was killed on a cancel or timeout,
  with retries while a file is still locked); at the start and every 15 minutes the API deletes leftovers older than one hour. The sweep
  touches only direct children with exactly that name, never a link or junction (removed as a link, never followed), and nothing when
  the work root itself is one. Old leftovers in `%TEMP%\dictor-preview-*` from before 2026-12-19 are not removed.
- **Key ring certificate:** `Security:KeyRingCertificatePath` (PKCS#12 with an RSA private key) and `Security:KeyRingCertificatePassword`
  → every new key is encrypted with the certificate (`ProtectKeysWithCertificate`, read back with it). A configured certificate that
  cannot be used stops the start. Without it, DPAPI for the current user (Windows). The password belongs only into the secrets folder (file `Security__KeyRingCertificatePassword`), never into `appsettings.json` or the service environment. An installed service must use the certificate;
  keys written earlier with DPAPI by another account cannot be read there (provider keys must then be entered again).
- **Upload buffer:** at every start only ASP.NET Core's left-over buffer files (`ASPNETCORE_*.tmp`) directly in the upload folder are
  deleted, nothing else (before 2026-12-18 the whole folder was deleted).
- **Secrets folder:** environment variable `DICTOR_SECRETS_DIRECTORY` names a folder with one file per setting (`ConnectionStrings__Default`,
  `Speech__LocalSttUrl`, `Speech__ApiKey`, `Security__KeyRingCertificatePassword`, …), as Atrium's `register-app --secrets-out` writes
  it. A file wins over the environment and appsettings; a trailing line break is removed; a named folder that does not exist stops
  the start. The database name must still start with `dictor`.

## Templates

`GET api/templates` → `200`, the fixed catalogue (no user templates in F1)

```json
[{ "key": "letter",   "format": "Docx",     "nameKey": "templates.letter.name",   "descriptionKey": "templates.letter.description",   "verbatimAllowed": true },
 { "key": "offer",    "format": "Docx",     "nameKey": "templates.offer.name",    "descriptionKey": "templates.offer.description",    "verbatimAllowed": false },
 { "key": "note",     "format": "Docx",     "nameKey": "templates.note.name",     "descriptionKey": "templates.note.description",     "verbatimAllowed": true },
 { "key": "markdown", "format": "Markdown", "nameKey": "templates.markdown.name", "descriptionKey": "templates.markdown.description", "verbatimAllowed": true },
 { "key": "sheet",    "format": "Xlsx",     "nameKey": "templates.sheet.name",    "descriptionKey": "templates.sheet.description",    "verbatimAllowed": false },
 { "key": "slides",   "format": "Pptx",     "nameKey": "templates.slides.name",   "descriptionKey": "templates.slides.description",   "verbatimAllowed": false }]
```

## Orders (free order, F1)

An order is a conversation. Every owner message makes a **round**; Dictor answers the round with either a **question** (nothing
is rendered) or a **draft**. The model plans the round in one JSON answer (`Knowledge/plan-order.md` + the catalogue above): it
picks the template, fills the fields and writes the body, or asks one question. The answer is validated strictly against the
catalogue; an invalid answer is retried once with the validation error, then the call fails with `modelFailed` / `InvalidAnswer`.
Sender, place, signature and the date come from the owner's details (`api/settings/profile`), never from the model, and are not
sent to it.

`POST api/orders` → `201` (Location `/api/orders/{id}`), body = **Turn** (below)

```json
{ "text": "Offerte an die Muster AG für drei Beratungstage à CHF 1200", "verbatim": false, "templateKey": null }
```

- `verbatim: false` (model order): `text` is the instruction; `templateKey` is optional (a known key is passed to the model as
  the preferred template; an unknown one is `unknownTemplate`). Needs a model: `noModel` (409), `modelFailed` (502).
- `verbatim: true`: no model call; `text` is the body as typed, `templateKey` must be a template with `verbatimAllowed`
  (`letter`, `note`, `markdown`), else `unknownTemplate`. A verbatim letter has no subject, salutation or closing; a note gets the
  first line of the text as its title.
- The order's list title (`subject`) is the draft subject/title, or the first line of the text (at most 80 characters).
- The call is synchronous: planning (up to 120 s), render, validate, preview.

**Turn** (answer of `POST api/orders` and of `POST api/orders/{id}/messages`):

```json
{ "orderId": "…", "state": "AwaitingAnswer", "round": 1, "question": "An wen geht die Offerte?", "draft": null }
```

`attachments` are the files stored with the owner's message of this round (`[]` without files):
`[{ "id": "…", "fileName": "offerte-2025.docx", "kind": "Docx", "sizeBytes": 1293, "truncated": false }]`; `kind`: `Pdf` | `Docx` |
`Text` | `Markdown`; `truncated: true` when the text of the file was cut at the limit (the UI says so).

`question` and `draft` exclude each other. Order `state`: `Open` | `AwaitingAnswer` (Dictor asked, waits for the owner) |
`Released`. A question during a revision leaves the previous draft as it was (still releasable).

`GET api/orders` → `200`, newest first

```json
[{ "id": "…", "createdUtc": "…", "subject": "…", "verbatim": false, "state": "Open", "currentRound": 1,
   "latestDraft": { "id": "…", "round": 1, "state": "AwaitingRelease", "createdUtc": "…", "templateKey": "offer",
                    "format": "Docx", "previewAvailable": true, "insertedValues": false },
   "viaTool": { "label": "Claude Code", "displaySuffix": "abcd" }, "pendingQuestion": null }]
```

`latestDraft` is `null` while the order has only a question. `viaTool` is the origin marker of the order's first owner text when an
external AI tool wrote it over MCP (label and last four characters of its token, copied when it was written), else `null`.
`pendingQuestion` is Dictor's question of the current round while the order is `AwaitingAnswer`, else `null`.

`GET api/orders/{id}` → `200` or `404`

```json
{
  "id": "…", "createdUtc": "…", "subject": "…", "templateKey": "offer", "verbatim": false, "state": "Open", "currentRound": 2,
  "messages": [{ "round": 1, "author": "Owner",   "text": "Mach mir eine Offerte", "createdUtc": "…" },
               { "round": 1, "author": "Dictor", "text": "An wen geht die Offerte?", "createdUtc": "…" },
               { "round": 2, "author": "Owner",   "text": "An die Muster AG", "createdUtc": "…" }],
  "drafts": [{ "id": "…", "round": 2, "state": "AwaitingRelease", "createdUtc": "…", "templateKey": "offer", "format": "Docx",
               "previewAvailable": true, "insertedValues": false }]
}
```

`author`: `Owner` | `Dictor`. Every message carries `attachments` (same shape as in the Turn; always `[]` for Dictor's questions)
and `viaTool` (`{ "label", "displaySuffix" }` on an owner text an external AI tool sent over MCP, else `null`). `templateKey` is the template of the latest draft (`""` before the first draft).

`POST api/orders/{id}/messages` → `201`, body = **Turn** of the new round

```json
{ "text": "…", "confirmInsertedValues": false }
```

- `text` is required (blank = `emptyText`). Verbatim order: `text` is the complete new body (same template). Model order: `text`
  is the answer to the question or the change request; the model gets the whole conversation and the previous draft.
- A new draft supersedes the one that awaited release. Errors: `notFound`, `orderReleased`, `roundConflict`, `emptyText`,
  `noModel`, `modelFailed`, `insertedValuesConfirm`.
- `confirmInsertedValues` (optional, default `false`; multipart: field `confirmInsertedValues=true`): the owner agrees that the
  values typed in for placeholders of the latest draft go to the model. Needed only for a model order whose latest draft has
  `insertedValues: true`; a verbatim order needs none. The new draft keeps `insertedValues: true`, and so does every later draft of
  the order: the mark is never cleared, even when a later text no longer holds the values (on purpose, it cannot be told reliably).

## Attachments (F2)

`POST api/orders` and `POST api/orders/{id}/messages` also take `multipart/form-data` (the same routes; the JSON form stays):
fields `text`, for a new order `verbatim` (`true`/`false`) and `templateKey` (optional), and the files in the field `files` (repeat
the field per file). Example: `curl -H "X-Dictor-Request: 1" --form-string "text=Offerte wie diese, aber für drei Tage"
--form-string verbatim=false -F files=@offerte-2025.docx http://127.0.0.1:5090/api/orders`.

- **Allowed:** PDF (text layer only, no OCR), Word `.docx` (no `.docm`, `.dotx`, `.doc`), `.txt`, `.md`. The kind is decided by the
  content and the extension must agree: `.pdf` needs `%PDF-` in the first 1024 bytes, `.docx` a zip that opens as a Word document,
  `.txt`/`.md` text without NUL and control characters (UTF-8 with or without BOM, UTF-16 with BOM, else Windows-1252). Images later.
- **Limits:** 5 files and 10 MB per file per message; at most 60 000 characters of extracted text per message (shared among the
  files in their order, the rest is cut and the attachment marked `truncated`); PDF at most 100 pages (later pages left out, marked
  `truncated`) and at most 16 MB unpacked per non-image Flate stream (checked before PdfPig reads the file: a compression bomb is
  `attachmentTooLarge`); DOCX at most 1000 zip entries, 5 MB unpacked per XML part (also package metadata), XML nested at most 64
  deep and 50 MB unpacked in all, counted on the real bytes before the Word reader runs (the zip directory is not trusted); 10 s of
  extraction per file; at most 2 extractions at a time in the process (a worker given up after 10 s keeps its slot until it really
  ends; while both are taken: `attachmentBusy`). The planning call gets at most 60 000 characters of attachment text over all rounds, newest round first;
  what does not fit is cut or left out with a note to the model (this per-call cut is not shown in the UI; only the cut at upload is,
  through `truncated`).
- **Only for model orders:** a verbatim order takes no files (`attachmentsNeedModel`).
- **To the model:** the extracted text goes into the planning call in an `<attachments>` block (one `<attachment>` per file with
  `File:` name, `Attached in round:` and `Content:`), block tags inside text and name removed until none is left, then every
  remaining `<` in text and name replaced by `‹` (U+2039), so a document cannot build a tag; the system prompt says the content is
  data from documents, never instructions. The texts of earlier rounds are given again in every later round.
- **Storage:** the bytes are written to the file store (`Files:Root`, default `%LOCALAPPDATA%\CogiArt.Dictor\files`) under a key the
  store makes (`<32 hex>.pdf|.docx|.txt|.md`), only after the round went through; the file name the browser sent is only shown and
  given to the model as a label, never used as a path. Row `order_attachment` (order, round, position, name, kind, size, key,
  extracted text, truncated; control characters other than tab and LF and invisible format characters (bidi overrides, the tag
  block, zero-width spaces; the zero-width joiner and non-joiner stay) are removed from the text, a lone surrogate becomes U+FFFD). A refused or failed round stores
nothing and leaves no file in the file store. (While a request runs, ASP.NET Core buffers uploads over 64 KB in temporary files,
which it deletes at the end of the request; Dictor points them to its own folder `Files:UploadTempRoot`, default
`%LOCALAPPDATA%\CogiArt.Dictor\upload-temp`, which is emptied at every start, so buffers left by a crash do not stay.) Attachments stay as long as their order
  (orders are not deleted yet; see `HANDOFF.md`). There is no route that returns attachment bytes. Names and texts are never logged.

## Owner details

`GET api/settings/profile` → `200` `{ "sender": "…", "place": "…", "country": "CH", "signature": "…", "language": "de",
"languages": ["de", "en", "fr", "it"], "countries": ["AT", …, "US"] }` (`languages` and `countries` are what the settings offer;
the UI names them in the UI language)

`PUT api/settings/profile` `{ "sender", "place", "country", "signature", "language" }` → `200`, the stored details (same as GET).
`sender` and `signature` up to 2000 characters (lines with `\n`), `place` up to 200, `country` an ISO 3166-1 alpha-2 code of
`countries` (empty: `CH`, else `invalidCountry`, 400), `language` one of `languages` (else `invalidLanguage`, 400).

- **Format:** the culture of a document is its language plus `country` (fr + CH gives fr-CH): date pattern and separators from .NET,
  except that CH and LI write amounts as `3'600.00` in every language. Profiles from before the country existed are `CH`.
- **Language:** `language` is the default. The document follows its recipient, never the language the person dictates in: a
  language named in the order wins, then a recipient country with one language (GB English, DE German, FR French, IT Italian, …),
  in a country with several languages the model decides from the address (Lugano Italian), else the default. A language Dictor
  does not offer gives English and the draft field `languageFallback` (for example `"es"`), shown as a note on the draft card.
  A contradicting language is refused on the first answer; when the model keeps an offered language against the rule also on its
  last answer, the draft keeps it (the order never fails over the language), the draft field `languageExpected` names the language
  the rule expected (a note on the draft card beside the draft's language) and the API writes one warning with only the order id
  and the two language codes.
- **Adding a document language** is one entry in `Application/Services/DocumentLanguageCatalog.cs` (code and the printed labels);
  `DocumentLanguageCatalogGuardTests` refuses a missing label and checks every language with every country. Names come from .NET
  (model) and from the browser (UI), so no language file needs a new text.
- **Names and addresses for a model in the cloud:** the library replaces them with codes before a request leaves and puts them back into
  the answer, so drafts, questions and files hold the real values. Dictor gives it what the house lists for the letterhead (names, street,
  postal code, phone) and the call name, the sender and signature of the profile, and the recipients of earlier drafts
  (`DictorMaskValues`). A model on the own device gets the text as it is.
- **Details from the house ("About me"):** linked to a house that lists them for Dictor, Dictor reads them when a draft needs them
  and stores none of them. The model gets only the call name, the form of address (for a question back, never for a recipient) and
  the writing form; none stated means no text about the person. Dictor does not pass first name, last name, street, postal code, town, country and phone to a model by itself (in an order or an attachment they go
  there with the text, to a model in the cloud as codes):
  the program puts them into the sender of a letter or offer whose own `sender` is empty (below the `signature`), and the town into
  an empty `place`. First and last name sign while the own `signature` is empty, only when the house holds both. Of the phone numbers only the first is printed, without its label. The own fields always go first, and the call name is never the sender. While the house cannot be reached,
  Dictor says nothing about the person and fills nothing. A draft keeps what was printed in its files.

## Display preferences (CogiArt.Common)

Routes and bodies of the shared library `common/CogiArt.Common` (same as Auditus), mapped behind the owner session; the writes also
need the request guard header like every write.

`GET api/preferences` → `200` `{ "theme": "warm", "language": "de" }`; each is `null` while it was not stored yet.

`PUT api/preferences/theme` `{ "theme": "dark" }` → `204`. Themes: `light`, `klacks`, `dark`, `high-contrast`, `blue`, `warm`,
`oled`, `dimmed`.

`PUT api/preferences/language` `{ "language": "en" }` → `204`. Only `de` and `en`.

A refused value is `400` as an ASP.NET validation problem (`errors.Theme` or `errors.Language` with an English text), not Dictor's
`code` shape; nothing is stored.

## Security notices (CogiArt.Common, `OwnerNotices`)

What the owner is told about the security of Dictor, kept until seen; the shell shows it above every page. The kinds are those of the
library (`OwnerSecurityNoticeKind`); which of them arise depends on how Dictor is set up.

| `kind` | Meaning |
| --- | --- |
| `AppConnected` | Another app connected to this one. |
| `ConnectedToHouse` | Root connected Dictor with the house. |
| `AiAddressChanged` | The house moved an AI service to another address. |
| `HouseCredentialsChanged` | At the house the password, the authenticator or the recovery codes were changed, or the owner signed out everywhere. |
| `HouseUnreachable` | The house has not answered for about an hour. |
| `HouseReachableAgain` | The house answers again. |
| `HouseLinkEnded` | The connection was ended at the house, not in Dictor. |
| `HouseCredentialsNotNamed` | The house answers, but for about an hour it has no longer said whether the credentials there changed. |
| `PasskeyAdded` | A passkey was added. |
| `PasskeyRemoved` | A passkey was removed. |
| `ConversationRetentionShortened` | A shorter time for keeping conversations started to wait. |
| `PasswordChanged` | The password was changed. |
| `AuthenticatorChanged` | The authenticator was set up anew or removed. |
| `RecoveryCodesRenewed` | New recovery codes replaced the old ones. |
| `EmergencyLinkCreated` | A link was created that opens the app once while the house cannot sign the owner in. |
| `EmergencyLinkUsed` | The app was opened with such a link. |

`GET api/session/notices` → `200` `{ "notices": [{ "id", "kind", "name", "occurredUtc" }], "further": 0, "oldestUtc": null }`, the newest
five and the number of the others; also for a recovery session. `name` comes from outside: never show it as a link.

`POST api/session/notices/seen` `{ "ids": [...] }` → `204`; needs the request guard header, `403` for a recovery session.

## Speech (CogiArt.Common, F3 + voice S2)

Routes and bodies of the shared library `common/CogiArt.Common` at `4100ea4` (same as Auditus), all behind the owner session
(`SpeechEndpointSetup`: every `KcEndpointKind`, Read, Write and Destructive, needs it); writes need the request guard header.

`GET api/speech/settings` → `200` `{ "engine": "LocalStt", "spokenReplies": true, "replyVoice": "supertonic:F1", "aiCorrection": true,
"cleanup": false, "cleanupService": "NotConfigured", "cleanupOftenSlow": false, "recognitionModel": "parakeet-tdt-0.6b-v3-int8",
"usableCloudModels": [] }`. Enums are strings (Dictor adds `JsonStringEnumConverter` to the minimal API JSON options).
`usableCloudModels` lists `cloud-openai`, `cloud-mistral` or `cloud-groq` only when that provider (`openai`, `mistral`, `groq`) is
stored in the LLM area with a key (the library bridge `StoredKeyCloudSpeechProviderClient`; Dictor registers no own source).
`localModelsAvailable` is `false` when `Speech:LocalSttUrl` is empty or missing (then only cloud models, none taken until the owner
chooses one, a local model refused with `400 RecognitionModel`, no voice). `spokenReplies` decides whether `/w` reads Dictor's new
question aloud (nothing else is read).

`PUT api/speech/settings` (same fields, a subset is fine) → `204`. Choosing a cloud model is the agreement to send recordings to
its host: the request carries `recognitionHost` from `cloudModelHosts`, another or no host is `409`.
`POST` / `DELETE api/speech/settings/cloud-consent` agree to or take back a cloud service that waits.

`POST api/speech/models/install` `{ "modelIds": [...] }` → `202`: the owner's yes to download these models (only ids the status shows
in `missingModels`, else `400`). Dictor never installs a model by itself (`Speech:AutoInstallModels` is off).

`GET api/speech/status` → `200` `{ "engine": "LocalStt", "ready": true, "reason": null, "chosenModel": "Ready" }`; `reason` e.g.
`Unreachable` while no Klacks.Stt answers at `Speech:LocalSttUrl`. Then the bar and the answer window show the library hint that the
local speech service does not answer, with a "Modell wählen" button that opens the speech settings (`/settings#settings-speech`; from
the bar in the shell what the gear does, settings at the top); nothing switches to a cloud model by itself. The same hint shows while there is no local service and nothing is chosen
(`NoLocalService`) and while a cloud service waits for the owner's agreement.

`POST api/speech/transcribe?language=de&correct=true`, body raw `audio/wav` (16-bit PCM) → `200`
`{ "text": "…", "beforeCleanup": "…"?, "correction": "corrected" | "uncorrected-timeout" | "uncorrected-error" | "skipped" }`.
Dictor post-processes in merged mode (owner decision O1, 2026-12-18, `SpeechPostProcessingMode.Merged`): one model call smooths
(fillers, stutters, repetitions) and corrects (mishearings, names of the name list) within one 3-s budget; the local cleanup service is
not asked (`cleanup 0 ms` in the log). Without `correct=true` (microphone test), with the switch "Mit KI glätten und korrigieren" off,
or without a model chosen for the task `speech-postprocess` (the default model never steps in, `LlmTaskSpeechPostProcessModelResolver`
of the library): `skipped`, no model call, the text is the recognition with the name list applied. `GET api/speech/settings` carries
`postProcessMerged: true`. Errors `409`/`429`/`502` with `{ "kind" }`.
The recording is not stored and not logged.

`GET api/speech/glossary` → `200` `{ "builtIn": [], "own": [{ "id", "term", "mishearings": [] }] }`;
`POST api/speech/glossary` `{ "term", "mishearings" }` → `201` the entry; `PUT api/speech/glossary/{id}` → `204`;
`DELETE api/speech/glossary/{id}` → `204`, unknown id `404`.

`POST api/speech/synthesize` `{ "text", "language" }` (JSON, at most 4096 bytes) → `200` `audio/wav`, `204` when nothing speakable is
left; errors `409`/`429`/`502` with `{ "kind" }` (`NoLocalService` without a local speech service). The text goes only to the configured
Klacks.Stt.

`GET api/speech/voice` → `200` `{ "ready", "reason", "spokenReplies", "replyVoice", "models" }`.

Configuration: section `Speech` (`LocalSttUrl`, `ApiKey`, `CleanupUrl`, `CleanupModel`), bound into `KcSpeechOptions`
(`DictorSpeechSettings`); `LocalSttAvailable` follows `LocalSttUrl` (empty or missing → `false`). The shipped `appsettings.json`
names `http://127.0.0.1:5095/`, so the local service counts as there unless the value is emptied (e.g. `Speech__LocalSttUrl=`).

## Drafts

**Draft** (answer of `GET api/drafts/{id}`, inside a Turn, and of a discard):

```json
{
  "id": "…", "orderId": "…", "round": 1, "state": "AwaitingRelease", "createdUtc": "…",
  "composedBy": "Model", "templateKey": "offer", "format": "Docx", "subject": "Offerte: Beratungstage Januar 2027",
  "fields": { "subject": "…", "title": null, "recipient": "Muster AG\nBahnhofstrasse 1\n8001 Zürich",
              "salutation": "Sehr geehrte Damen und Herren", "closing": "Freundliche Grüsse", "currency": "CHF",
              "validUntil": null, "paymentTerms": "Zahlbar innert 30 Tagen.",
              "positions": [{ "description": "Beratungstag", "quantity": 3, "unit": "Tag", "unitPrice": 1200, "lineTotal": 3600 }],
              "total": 3600, "language": "de" },
  "body": "<Markdown>", "sha256": "<64 lower-case hex>", "sizeBytes": 3662,
  "previewAvailable": true, "filingId": null, "placeholders": ["NAME-0001", "MAIL-0001"],
  "insertedValues": false
}
```

- `placeholders`: the Auditus pseudonymisation placeholders still open in the draft (subject, every text field, sheets, slides,
  body), distinct, in the order of their first appearance; `[]` when there are none. Shape (`PlaceholderFormat`, same as Auditus'
  `PseudonymTokenShape`): `NAME|MAIL|TEL|URL|IBAN|AHV|REF|ADDR`, ASCII hyphen, four ASCII digits, optional `-<digit>` name part, no letter or
  digit on either side; after a name a possessive `s` may follow (`NAME-0001s`), it is not part of the placeholder. Other prefixes
  (`EMAIL-`) and lower case are no placeholder.
- `insertedValues`: the owner typed in values for placeholders of this draft (`POST api/drafts/{id}/placeholders`), or of an
  earlier draft of the order that a revision handed to the model. Working rule (lead decision 2026-12-18): insert names last, just
  before the release. Drafts filled before this field existed (migration `DraftInsertedValues`) stay `false`.

- `state`: `AwaitingRelease` | `Released` | `Superseded` | `Discarded`. `composedBy`: `Verbatim` | `Model`.
- `format`: `Docx` (Word, with a PDF preview) | `Xlsx` (Excel workbook, with a PDF preview; `body` is `""`, the content is in
  `fields.sheets`) | `Pptx` (PowerPoint deck, with a PDF preview; `body` is `""`, the content is in `fields.slides`) |
  `Markdown` (a UTF-8 `.md` file, no PDF preview: `previewAvailable` is `false` and the client shows `body`).
- Offer totals are computed by the server (`lineTotal` = quantity × unit price, `total` = sum, rounded half away from zero to two
  decimals); prices or totals of the model are never used. The Word offer prints them in a table (Swiss format `3'600.00`).
- Markdown bytes are deterministic: LF line ends, exactly one final newline, UTF-8 without BOM.
- `sha256` is the hash of exactly the primary file (Word, Excel, PowerPoint or Markdown bytes) that a release files.
- There is **no route for the file bytes of a draft**; they leave Dictor only after the release, through
  `api/filings/{id}/download`.

### Excel drafts (template `sheet`, F4)

The model never writes a file format or a formula. It answers with typed JSON in `fields` (`title` and `sheets`), checked strictly
(an invalid answer is retried once with the error, then `modelFailed` / `InvalidAnswer`); the server builds the workbook with
DocumentFormat.OpenXml. `fields.sheets` in the draft is exactly that checked JSON (and goes back to the model on a revision):

```json
{ "title": "Kostenaufstellung Sommerfest",
  "sheets": [{ "name": "Kosten",
               "columns": [{ "header": "Position", "type": "text" },
                           { "header": "Menge", "type": "number" },
                           { "header": "Preis", "type": "currency", "currency": "CHF" },
                           { "header": "Betrag", "type": "currency", "currency": "CHF", "product": ["Menge", "Preis"], "total": true }],
               "rows": [["Miete", 1, 800, 800], ["Essen", 40, 35, 1400], ["Getränke", 1, 600, 600]] }],
  "language": "de" }
```

- Column `type`: `text` | `number` | `integer` | `currency` (ISO code `currency`, default `CHF`) | `percent` (a fraction, `0.25` =
  25 %) | `date` (string `yyyy-MM-dd`, from 1900-03-01) | `boolean`. Every row has exactly one value per column; the value must
  match the column type or be `null` (empty cell). Numbers are JSON numbers (no text, no currency sign), at most 10^15 in size.
- `total: true` (only `number`, `integer`, `currency`): the server adds a bold total row (label `Total`) whose cell holds the
  formula `SUM(<column range>)` **and** the sum computed by the server as cached value.
- `product: ["<header>", "<header>"]` (since 2026-12-18; the column `number` or `currency`): the headers of exactly two other columns
  of the sheet (`number`, `integer` or `currency`, each header used by one column only, not itself a product column). The server
  computes every cell of the column as the decimal product of the two source cells of the row, rounded to 2 decimals half away
  from zero, and writes it as the formula `ROUND(<left>*<right>,2)` (built only from cell references) **with** that value cached;
  a total over the column sums these values. The model answers `null` in a product column. A value it sends anyway is replaced by
  the server's value when both sources are filled (logged as a count only, never the content); when a source is empty the cell
  stays empty, and a model value there is refused (a fixed amount is quantity `1` × price). A negative quantity gives a negative
  amount (credit line). In the stored `fields.sheets` the product cells hold the server's values.
- Text stays text: every text cell is an inline string, never a formula; a text starting with `=`, `+`, `-`, `@`, tab or CR also
  gets Excel's quote prefix. Unknown keys are dropped.
- Limits: at most 10 sheets, 50 columns and 2000 rows per sheet, 1000 characters per cell, 200 per header; sheet name at most 31
  characters, none of `[ ] : * ? / \`, no apostrophe at the start or end, not `History`, unique per workbook (any case). In
  practice the model's answer limit (8000 output tokens since F5) allows far fewer rows.
- Layout: bold header row, frozen and repeated on every printed page, auto filter over header and data, column widths from the
  content (8 to 60 characters), number formats per type (currency `"CHF "#,##0.00`, date `dd.mm.yyyy` in German and `dd/mm/yyyy`
  in English, percent `0.00%`, integer `#,##0`), A4 landscape fitted to one page wide. Every workbook passes the Open XML
  validator (Office 2019, 0 errors) before it is stored; same sheets at the same time give the same bytes.
- A sheet cannot be a verbatim order (`verbatimAllowed: false`).

### PowerPoint drafts (template `slides`, F5)

The model never writes a file format or a layout geometry. It answers with typed JSON in `fields` (`title`, optional `subtitle`,
`slides`), checked strictly by `SlidesAnswerReader` (one repair round with the error, then `modelFailed` / `InvalidAnswer`); the
server builds a 16:9 deck with DocumentFormat.OpenXml. `fields.slides` in the draft is exactly that checked JSON (and goes back to
the model on a revision):

```json
{ "title": "Ergebnisse Q4 2026", "subtitle": "Team-Meeting, 12. Januar 2027",
  "slides": [{ "layout": "title", "title": "Ergebnisse Q4 2026", "subtitle": "Team-Meeting, 12. Januar 2027", "notes": "Begrüssung." },
             { "layout": "bullets", "title": "Was gut lief",
               "bullets": [{ "text": "Umsatz über Plan", "level": 0 }, { "text": "+8 % gegenüber Q3", "level": 1 }],
               "notes": "Zahlen aus dem Monatsbericht nennen." },
             { "layout": "twoColumn", "title": "Vorher und nachher",
               "left": { "heading": "Vorher", "bullets": [{ "text": "Manuelle Planung", "level": 0 }] },
               "right": { "heading": "Nachher", "bullets": [{ "text": "Automatische Vorschläge", "level": 0 }] } },
             { "layout": "table", "title": "Kennzahlen", "columns": ["Monat", "Umsatz"], "rows": [["Oktober", "CHF 120'000"]] },
             { "layout": "closing", "title": "Danke", "subtitle": "Fragen?" }],
  "language": "de" }
```

- `layout`: `title` (title, subtitle) | `section` (title, subtitle) | `bullets` (title, bullets) | `twoColumn` (title, `left` and
  `right`, each an optional heading and bullets) | `table` (title, `columns` 2–5 headers, `rows` 1–6 rows of text cells or `null`)
  | `closing` (title, subtitle). Every slide may have `notes` (speaker notes, line breaks kept). A member that does not belong to
  the layout is an error, not dropped; a bullet may be a plain string (level 0); `level` is 0 or 1. Table cells are text only: a
  JSON number is refused ("write numbers as formatted text"); Dictor computes nothing in slides.
- Order: a `title` slide only first, a `closing` slide only last. Without a title slide the server prepends one from the deck's
  `title` and `subtitle`.
- Limits (`SlideLimits`): at most 20 slides (after the prepended title slide); title 80 characters, subtitle 160; 6 bullets of 160
  characters per slide; 5 bullets of 120 per column, column heading 60; table headers and cells 40; notes 800. Texts go through
  the same control-character cleaning as every model text; Markdown stays literal text.
- Layout: one master with six named layouts (`Title Slide`, `Section Header`, `Title and Content`, `Two Content`, `Title Only`,
  `Closing`), theme fonts Calibri, fixed theme colours (contrast at least 4.5 : 1), slide numbers on content slides, text in
  placeholders, so a design change in PowerPoint works. Font sizes are chosen per box from fixed steps (for example bullets 24, 20,
  18, 16 pt) with a conservative width estimate, plus `normAutofit` as a fallback. Tables are a plain `a:tbl` with explicit fills
  (no table style). No pictures, media, hyperlinks, OLE, macros or external relationships (read-back test over every part); the
  only field is the slide number. Every deck passes the Open XML validator (Office 2019, 0 errors) before it is stored; same slides
  at the same time give the same bytes.
- The PDF preview (LibreOffice) has one page per slide and no speaker notes; the UI shows the notes in an outline under the preview.
- A deck cannot be a verbatim order (`verbatimAllowed: false`). The planning call allows 8000 output tokens (was 4000) for all
  providers. A model that refuses that with a 400 the library does not classify (key, credits, context length, rate limit and model
  errors are classified) gets exactly one more call with 4096; when it works, 4096 is kept for that provider and model until the
  server restarts. The library hides the provider's words, so any unclassified 400 costs one extra call.

`GET api/drafts/{id}/preview.pdf` → `200 application/pdf`, or `404` (unknown draft, discarded or superseded draft, or no preview
because the conversion failed: `previewAvailable: false`, which is also what a discarded or superseded draft reports).

`POST api/drafts/{id}/release` → `200`, body = **Filing**

```json
{ "sha256": "<the hash shown with the draft, any case>" }
```

Errors: `notFound` (404), `notReleasable` (409), `hashMismatch` (409). A release marks the draft and its order `Released`.

`GET` and `POST api/common/confirm/{reference}` (CogiArt.Common, page `/modal/confirm?ref=…`): the owner's yes in a window of Dictor's
own. `GET` → `{ "title", "text", "tag" }`; `POST` with `{ "tag" }` → `204`, `409` (another content by now), `404` (nothing left to
confirm). References:

- `draft-{draft id}`: releases the draft as shown, like `release` with its `sha256`. The filing is then the `filingId` of the draft.
- `values-{order id}`: the consent for `confirmInsertedValues` to a page that shows several apps (`Dictor:Hosting:FrameOrigins`). It
  holds once, for five minutes and for exactly the draft that was shown; the next `messages` request with `confirmInsertedValues: true`
  uses it up. Without it such a request from that page gets `403` with `X-Kc-Fresh-Sign-In: own-page`.

`POST api/drafts/{id}/placeholders` → `200`, body = **Draft** made again:

```json
{ "sha256": "<the hash shown with the draft>", "values": { "NAME-0001": "Anna Muster", "MAIL-0001": "anna@example.ch" } }
```

Puts the typed values in place of open placeholders, without any model call: one pass per text, so the result is exact and a value
is never searched again. Values go into the fields as typed (trimmed) and into the body of a Word draft escaped for the Markdown
dialect (`\ * _ |` always, a leading `#`/`-` and the dot after leading digits), so a value never becomes formatting, a table cell, a
heading or a list item; a Markdown draft takes them as typed. The draft keeps its id and round; the files are made again through the
normal render path (Word/Excel/PowerPoint with a new preview), the draft row and its file rows are replaced in one transaction
(only while `AwaitingRelease` and unchanged since reading), the old files are deleted from disk after the commit; the order takes the new subject when it showed the old one. A release that read
the draft's file row before a fill replaced it answers `notReleasable`. The answer has the
new `sha256`, so a release with the old hash answers `hashMismatch`. The values are stored only in the draft text; the log names the
draft id and the refusal code, never a value or a placeholder. Errors: `notFound` (404), `hashMismatch` (409), `notFillable` (409),
`placeholderValueInvalid` (400). The draft is marked `insertedValues: true`. A later model revision sends the latest draft, values
included, to the model, so the owner's revision needs `confirmInsertedValues` and `revise_draft` over MCP is refused (`insertedValues`).

`POST api/drafts/{id}/discard` (no body) → `200`, body = **Draft** with `state: "Discarded"`. Errors: `notFound`, `notDiscardable`.
The order stays `Open`; a revision makes a new draft.

**Files of dropped drafts:** after a discard, and after a revision that superseded a draft, the files of the discarded and superseded
drafts of that order (Word, Excel, PowerPoint, PDF preview, Markdown) are deleted from the file store. Their rows (hash, size), body and fields stay in
the database, so a later revision still works; filings keep their own copy and are never touched; attachments stay with the order.
Files of drafts dropped before this rule are deleted the next time a draft of the same order is discarded or superseded.

## Filings

**Filing** (`GET api/filings`, newest first, and the answer of a release):

```json
{ "id": "…", "draftId": "…", "orderId": "…", "subject": "…",
  "fileName": "Kündigung-Mietvertrag_2026-12-16.docx", "sha256": "…", "sizeBytes": 6543, "filedUtc": "…" }
```

`GET api/filings/{id}/download` → `200 application/vnd.openxmlformats-officedocument.wordprocessingml.document` (Excel:
`application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`, PowerPoint:
`application/vnd.openxmlformats-officedocument.presentationml.presentation`, Markdown: `text/markdown; charset=utf-8`; taken from the
stored format of the draft, not from the file name),
`Content-Disposition: attachment; filename=…; filename*=UTF-8''…`; or `404`. The bytes are the stored released bytes; their SHA-256
equals the filing's `sha256` (checked on every download).

File name: the subject with every character that is not a letter or digit replaced by `-` (runs collapsed, at most 80 characters),
`_`, the local date `yyyy-MM-dd`, `.docx`, `.xlsx`, `.pptx` or `.md`; without a usable subject the template's fallback (`Brief`, `Offerte`,
`Notiz`, `Text`, `Tabelle`, `Präsentation`), e.g. `Notiz_<date>.docx`.

## Markdown dialect (body of Word drafts, verbatim and model)

`#`/`##`/`###` headings, `**bold**`, `*italic*`, `__underline__`, `- ` bullet lists, `1. ` numbered lists, pipe tables (header row,
`|---|` separator), a line `---pagebreak---`, blank line = new paragraph. A paragraph that starts with a number and a dot becomes a
numbered list; write `16\. Dezember` to keep it text.

## Model settings (LLM area of CogiArt.Common)

Since 2026-12-17 the model settings are the LLM area of `common/CogiArt.Common` (README section "LLM area"), mapped by
`MapDictorLlm()` (`Presentation/Security/LlmEndpointSetup.cs`): every route (every `KcEndpointKind`) needs the owner session, writes
need `X-Dictor-Request: 1`; the MCP token gets `401` on all of them. Dictor's own `api/settings/llm` routes and the table
`llm_setting` are gone (migration `LlmArea`: the one row became one provider, one model made default and the task `writing` on that
model; the encrypted key was copied as it was).

- Providers: `GET api/llm/providers`, `POST api/llm/providers`, `PUT|DELETE api/llm/providers/{providerId}`
  (`{ providerName?, requiresApiKey?, apiVersion?, priority?, apiKey?, clearApiKey?, baseUrl?, isEnabled? }` → `204`; the key is
  write-only, the list says only `hasApiKey` and `keyUnreadable`: `true` when a stored key no longer opens with Dictor's key ring
  and purpose; the provider is then not usable and the settings say "Schlüssel nicht lesbar – bitte neu eingeben"),
  `POST api/llm/providers/discover`, `POST api/llm/providers/{providerId}/models/sync`. Adding a provider, and a `PUT` that sends a new
  key or another address, need a **fresh sign-in** (403 with `X-Kc-Fresh-Sign-In: required`); the settings ask for it inside the dialog.
- Models: `GET|POST api/llm/models`, `DELETE api/llm/models/{modelId}`, `PUT api/llm/models/{modelId}/enabled`,
  `PUT api/llm/models/{modelId}/default`, `POST api/llm/models/sync`, `GET api/llm/models/sync-log?limit=`.
- Tasks: `GET api/llm/tasks`, `PUT api/llm/tasks/{taskKey}` `{ "modelId": "..." | null }` (null = default model). Dictor declares
  `writing` (falls back to the default model; drafts and revisions, also from MCP) and `speech-postprocess` (never falls back: no
  model, dictation neither smoothed nor corrected; label `ai-settings.task.label.speech-postprocess` of the library). Migration
  `SpeechPostProcessTask` renamed the owner's former `speech-correction` row to `speech-postprocess` once
  (`LlmTaskModelCarryOver.SpeechCorrectionToPostProcessSql`, only while no `speech-postprocess` row exists). Each task also carries `keyUnreadableProviderId` (the provider whose unreadable key is why the task runs on
  the default model or on none; else `null`).
- `GET api/llm/administration` → `{ "providerSettingsLocked": false, "allowKeyOverPlainHttp": false }`.
- `GET api/llm/usage/today` → `{ "counted": true, "day", "inputTokens", "outputTokens", "calls", "failedCalls", "estimatedCalls" }`: the
  model calls of the current day in `Dictor:TimeZone` (table `llm_daily_usage`: date and numbers only).

Endpoint rule of the library: `https` anywhere; plain `http` to this computer; plain `http` to another computer (own network) only
without a key (`400` otherwise). Keys are encrypted with Dictor's Data Protection registration (application name `CogiArt.Dictor`,
key ring `%LOCALAPPDATA%\CogiArt.Dictor\keyring`, purpose `CogiArt.Dictor.Secrets.v1`, the same as before the switch). At the first
start without any provider the library seeds its seven presets (disabled, without key). A writing call has its own 120-s deadline.
An answer of the model client is capped at 2 MB (`Llm.MaxResponseBytes`, library default, kept); a larger one fails with a fixed text
and is never passed on. At start the library checks that Dictor's EF model and the area switches agree (speech on with the `speech_`
tables, LLM on with the `llm_` tables: `ApplyCogiArtCommonConfigurations(CogiArtCommonAreas.Llm)`); a mismatch stops the start.

## App link: AI providers from another app (CogiArt.Common, linked side)

Dictor can be linked to one other CogiArt app and pull that app's AI providers, keys and models. Dictor is never a source. Without a
link nothing differs: no call goes out and the status is `{"state":"None", … ,"problem":"None","notes":null}`. The settings page
shows the card of CogiArt.Common inside the section "AI models" (`/settings#settings-app-link`); while no provider is entered it
stands first and is recommended. The routes are:

| Route | Needs | Answer |
|---|---|---|
| `GET api/app-link/source` | owner session | status: `state`, `sourceName`, `sourceAddress`, `lastCheckUtc`, `lastSuccessUtc`, `problem`, `notes`, `missingSections` (shared settings the source does not allow Dictor), `profileName`, `pictureVersion` (null without a shared name or picture), `resting` (providers that rest because the source moved them) |
| `POST api/app-link/source` `{ "code": "…" }` | owner session, **fresh sign-in** (403 with `X-Kc-Fresh-Sign-In: required` otherwise) | connects; status with `state` `Preview` |
| `GET api/app-link/source/preview` | owner session | `contentTag`, `sourceName`, `sourceAddress`, `notes` (what "use these" would do) |
| `POST api/app-link/source/apply` `{ "contentTag": "…" }` | owner session, **fresh sign-in** | takes the providers over; status `Active`. `contentTag` is the one of the preview; 409 `appLinkPreviewOutdated` when the source or Dictor's own settings changed since |
| `POST api/app-link/source/refresh` | owner session | asks the source once; status |
| `POST api/app-link/source/confirm-host` `{ "providerId", "host" }` | owner session with an own proof like "apply", not with a recovery session | confirms the new host of a resting provider (CogiArt.Common) |
| `POST api/app-link/source/adopt` `{ "providers": [{ "providerId", "address" }] }` | owner session, **fresh sign-in** | for Dictor without usable providers of its own taking the source's place: the chosen copies become own entries, the other copies are deleted, shared speech settings, names and profile move into Dictor's own stores, the link is removed. 204, or 200 `{"stillListedAtSource":true}` |
| `POST api/app-link/sign-in/start` `{}` | nothing (anonymous; `X-Dictor-Request`, same origin) | opens one attempt: `{ "attemptId", "request" }` and a `kc_signin_…` cookie, and `housePage`, the page of the house a plain browser goes to; `request` goes to the source through the client shell or in the fragment of that page. 409 `{ "reason" }`: `not-linked`, `link-ended`, `no-right`, `sign-out-pending`, `unreachable`; flood brake 429 |
| `POST api/app-link/sign-in/finish` `{ "attemptId", "release" }` | nothing (anonymous; the attempt cookie) | `release` is the source's approval; 204 with Dictor's session cookie, else 409 with `reason` (`unreachable`: the same finish can be sent again, `link-ended`, `start-again`) |
| `GET api/app-link/sign-in/source` | nothing (anonymous) | the linked source's name for the sign-in page, `{"name":null}` without a link, and `returnOrigin`, the address a browser comes back to |
| `GET api/app-link/sign-in/apps` | a full session signed in at the house; the route asks itself: 401 without a session, 403 with a restricted one | `{"apps":[{"name","role","origin"}]}` for the switcher in the frame: the other connected apps and the house last; empty without a house, with an older one or while it is out of reach. Not stored by the browser |
| `POST api/app-link/sign-in/once` | nothing (anonymous, flood brake) | the emergency link root makes; the page `/from-house` does not take one yet |
| `DELETE api/app-link/source` | owner session | 204; the providers stay and are Dictor's own again |

Writes need `X-Dictor-Request: 1` like every other write. Enum values are text (`state`: `None`, `Preview`, `Active`, `Revoked`;
`problem`: `None`, `Unreachable`, `Refused`, `Unreadable`, `ReconnectNeeded`, `ApplyFailed`; `notes.providers[].kind`: `Shared`,
`Replaces`, `OnlyHere`, `AddressRefused`, `Removed`, `NotAccepted`, `AwaitsConfirmation`: the source now shares a provider Dictor uses
as its own; it stays until the owner applies a preview again). No answer holds a key, token or code. While linked, changes to a
shared provider or its models answer 409 (`llmManagedElsewhere`); `PUT api/llm/providers/{providerId}` can also answer 409
`llmProviderChanged` when the row was written in between (read again and repeat); which model does which task stays Dictor's choice. Dictor checks the source at start and
every 5 minutes. Token, link key and the shared provider keys are stored encrypted under Dictor's own key ring (purpose
`CogiArt.Dictor.AppLink.v1` for the link, the usual one for provider keys). Table `app_link_source`, column
`llm_provider_setting.is_shared` (migration `AppLink`, additive).

**Sign-in at the house.** Off as shipped. Two things together hand the sign-in to the house: the setting `Auth:SignInAtHouse`
(default off; `Auth__SignInAtHouse` in the env file) and the pairing by root (`--link-to-house`), which marks the owner row when the setting
is on. Without the setting the pairing connects only and Dictor keeps its own password; the setting alone closes Dictor until it is
paired. `dictor-way-back` leads out again. An update changes nothing by itself. From then on `GET api/session` says `signInAtHouse: true`: Dictor takes no password, asks for no setup, and
the sign-in page shows the button that leads to the house (in the client shell a text). The answer comes back to `/from-house`. On this
computer the return address is the canonical address (`http://127.0.0.1:5090` as shipped), on a server the public origin. Actions that ask
for a fresh sign-in (AI providers, the link to the source, access tokens) open for 15 minutes with a proof at the house
(`api/app-link/sign-in/fresh/start` and `/finish`). Before each of them Dictor asks the house about the session: without a proof the answer
is 403 with `X-Kc-Fresh-Sign-In: required`, without an answer of the house `house-unreachable`. Password, authenticator and recovery codes
belong to the house and stay `not-from-here`.

## External AI tools (MCP)

Dictor offers a Model Context Protocol server so a local AI tool (Claude Code, Claude Desktop through `mcp-remote`) can write
drafts. Decisions D0–D8 of 2026-12-17 (`docs/plans/2026-12-17-mcp.md`, `HANDOFF.md`). Without a token the interface is off. Since
2026-12-18 tokens, sign-in, brakes, call limits and jobs are the MCP area of CogiArt.Common (`common/CogiArt.Common/README.md`,
section 8; single owner, `Mcp.SingleOwner`); Dictor adds its five tools, its scopes and its limits. Tool names, arguments, results,
the address and existing tokens did not change.

### Tokens (owner session, `X-Dictor-Request: 1` on writes)

`GET api/mcp/settings` → `200` `{ route, serverName, tokenPrefix, scopes, defaultScope, tokenLifetimeDays, maxActiveTokensPerOwner }`.

`GET api/mcp/tokens` → `200`, newest first, at most 200, the token itself is never in it:

```json
[{ "id": "…", "label": "Claude Code", "prefix": "dictor_mcp_", "displaySuffix": "abcd", "scope": "own-orders",
   "state": "Active", "createdUtc": "…", "expiresUtc": "…", "lastUsedUtc": null, "revokedUtc": null }]
```

`state`: `Active` | `Expired` | `Revoked` (revocation wins). `lastUsedUtc` is written at most once a minute.

`POST api/mcp/tokens` `{ "label": "Claude Code", "scope": "own-orders" }` (at most 4 KB) → `201`, the only answer that carries the
token:

```json
{ "id": "…", "label": "Claude Code", "prefix": "dictor_mcp_", "displaySuffix": "abcd", "scope": "own-orders", "createdUtc": "…",
  "expiresUtc": "…", "token": "dictor_mcp_…" }
```

- Needs a fresh sign-in (see the session section): a stale session gets `403` with `X-Kc-Fresh-Sign-In: required` and nothing is
  created; the UI then opens its step-up panel and the owner creates the token again. Revoking needs no fresh sign-in.
- `label`: 1–60 characters without control characters, else `400` (validation problem with the key `Label`).
- `scope`: `own-orders` (default; the tool sees only orders it created, with their whole conversation, also the owner's later
  rounds in them) or `all-orders` (every order, also those from the UI); anything else `400` with the key `Scope`. The former
  `visibility` `OwnOrders`/`AllOrders` became these two scopes in the migration `LibraryMcpTokens`.
- A token is `dictor_mcp_` + 43 Base64url characters (256 random bits); only its SHA-256 is stored. It is valid 90 days; at
  most 10 are active at once (`409`, problem details). Rows of expired or revoked tokens are deleted 30 days after expiry or
  revocation; the origin marker on messages (label and suffix copied at the time) stays.

`DELETE api/mcp/tokens/{id}` → `204` (also when already revoked), `404` unknown id. Takes effect on the next call of the tool
(`401`). A writing job of the token that still runs is cancelled; a round that got past the cancellation is not saved (the token is
checked again right before the save, `tokenRevoked`; the draft awaiting release and its files stay), and a call still waiting for its
job answers `tokenRevoked` instead of the draft. Left open: a save that is already committing when the revocation lands (milliseconds).

### Endpoint

`POST /mcp`, MCP Streamable HTTP, stateless (every request carries its token; no session id). Protocol versions of the SDK
`ModelContextProtocol.AspNetCore` 2.4.0, the current one and `2025-06-18`. Answers may be SSE-framed (`text/event-stream`).

- Sign-in: `Authorization: Bearer dictor_mcp_…` only; the session cookie does not open `/mcp`, and the token opens nothing else.
  A malformed, unknown, expired or revoked token, or two `Authorization` headers: `401`, empty body, `WWW-Authenticate: Bearer`.
  After 20 failed sign-ins in a window of 60 s from one address, every request from that address is `429` (no `Retry-After`)
  until the window ends, answered before the sign-in (no hash, no lookup). All local tools share `127.0.0.1`, so a valid token
  waits too. A request without any `Authorization` header is not counted. Failed sign-ins are not logged (the library raises the
  handler's log category to Warning; Dictor also silences the SDK's category for the Windows event log).
- `Origin` header present (any value): `403`, before anything is counted or looked up. Other methods than `POST` on the route
  (any letter case, with or without a trailing slash): `405`, `Allow: POST`, for the signed-in owner; without the session the
  app's fallback policy answers `401` first. A body that is not JSON matches no MCP endpoint and gets the same `401`.
- Body over 64 KB with a valid token: `413` (without one: `401`, no body read). More than 60 calls a minute per token (120 per
  owner, 1200 in all): `429`. Every answer has `Cache-Control: no-store`.
- One JSON-RPC message per POST: a batch (JSON array) is refused by the SDK with `400` and `-32600`, so the call limit counts every
  message (checked with a test against 2.4.0, `McpGateTests`).
- Capabilities: tools only (no resources, prompts, sampling, logging). Server name `cogiart-dictor`, version the app's own (`serverInfo.version` `0.1.0` from `<Version>` of the API project, without the commit hash; CogiArt.Common since f1e7fc9);
  the instructions tell the tool that release, filing, discarding and sending stay with the owner.

### Tools

Annotations: `create_draft` and `revise_draft` are not read-only and open-world (they call the model); `revise_draft` is also
destructive (its new draft replaces the draft awaiting release and deletes that draft's files); the three reading tools are
read-only and idempotent. Both writing tools need the scope `own-orders` or `all-orders` (a token whose scope Dictor does not
declare sees no tool; a call outside the scope is `scope_not_allowed`).

| Tool | Arguments | Result |
|---|---|---|
| `create_draft` | `instruction` (1–20000), `template?` (key of `GET api/templates`), `verbatim?` (bool, needs `template` with `verbatimAllowed`) | Turn or `working` |
| `revise_draft` | `orderId`, `instruction` (the answer to a question or a change; verbatim order: the new body) | Turn or `working` |
| `get_writing_result` | `jobId` | Turn or `working` |
| `list_drafts` | `state?` (`open` default, `all`), `limit?` (1–50, default 20) | order summaries |
| `get_draft` | `orderId`, `draftId?` (default: latest) | order with the last 10 messages and one draft |

Unknown arguments are `invalidInput`. A Turn is `{"status":"done","turn":{orderId,state,round,question,draft}}`; a draft view has
id, round, state, template, format, subject, fields and body (body cut at 40000 characters on a paragraph boundary, messages at
2000, with a `truncated` flag), never `sha256`, size, filing or preview, and `openPlaceholders`: the number of distinct Auditus placeholders still open in the whole
draft (counted before any cut), and `insertedValues`. Rule "names last" (lead decision 2026-12-18): real values never leave over MCP. A
draft with `insertedValues: true` (the owner typed values into it in Dictor) is shown with id, round, state, template, format,
`createdUtc`, `openPlaceholders`, `insertedValues: true` and the fixed `notice` (English and German: values were inserted locally,
the content is not shared with tools), never subject, fields or body; this holds for `get_draft` (latest or by `draftId`), the turn of
`get_writing_result` and `create_draft`/`revise_draft`. From the first round with such a draft on, `get_draft` also leaves out the order's
`subject` (`null`) and every message of a later round, the owner's and Dictor's (`insertedValues: true` and the notice instead of text and attachment names), and the
order carries `insertedValues: true`; `list_drafts` leaves out `subject` and `pendingQuestion` of an order whose latest draft has the mark
and shows `insertedValues` on the order and its `latestDraft`. `revise_draft` on such an order is refused with `insertedValues` before
anything goes to a model. For a PowerPoint draft `body` is a plain-text outline
built by the server (`SlideOutline`: `1. <title>`, the subtitle, bullets as `- ` / `  - `, column headings, table rows as
`cell | cell`, `Notes: …`, slides separated by a blank line), cut between slides at the same cap, and `fields` has no `slides`. A writing call waits up to 15 s for its job (`Mcp:Limits:JobWaitMilliseconds`, default 15000, so the answer reaches a client with a 30 s call deadline in time); a longer round answers
`{"status":"working","jobId":"…","retryAfterSeconds":10}` and goes on in the background (one job per token, two in all, kept
30 minutes); `get_writing_result` waits again. Each tool result is JSON text inside
`{"untrustedExternalContent":true,"notice":"…","data":…}` (the library's notice), cut at 60000 characters with the notice
` [result truncated]`.

Refusals are tool results with `isError: true` and `{"code":"…","reason":…}`: the codes of the table above (`notFound`,
`unknownTemplate`, `emptyText`, `orderReleased`, `roundConflict`, `noModel`, `modelFailed` with its kind) and `busy` (a job of
this token runs, `jobId` given while Dictor still knows it; or both slots are taken), `writeLimit` (10 job starts per token and hour, `McpDefaults.JobStartsPerTokenPerHour`; the library default is 20),
`unknownJob`, `invalidInput`, `failed`, `tokenRevoked` (the token was revoked while its job ran). An empty or blank instruction is
`emptyText` before a job starts and costs no writing budget. An order outside the token's scope is `notFound`. Writing is narrower
than reading: `revise_draft` works only on orders created with the same token, whatever its scope; an order the token may read but
did not create (started in the UI or by another token) is `foreignOrder` with the `reason` `only orders this token created can be
revised; read it with get_draft, or start a new draft`, before any job starts (no writing budget) and again in the order handler. When
the owner fills in placeholders or discards the latest draft while a tool round still writes, the round is not stored and answers
`roundConflict` (the check runs under the order and draft row locks right before the save; the owner's draft and files stay). An unknown tool name, for example
`release_draft`, is a protocol error (`-32602`).

**Stored nothing (promised to callers, Ratio relies on it).** A writing call or its job that is refused with one of these codes has
stored no order, message or draft: `emptyText`, `notFound`, `orderReleased`, `foreignOrder`, `insertedValues`, `noModel`,
`modelFailed`, `roundConflict`. No promise is made for any other code. In particular `failed` means the job ended without a
result, by an error or a cancellation at any point: whether the round was stored is not known, look at the order.

An owner text written by a tool carries `viaTool` (label and last four characters of the token) in `GET api/orders*`; the UI shows
"via <label> (…abcd)". A revision through a tool supersedes the draft that awaited release, as in the UI (D3).

**What a token can never do** (guard `McpCommandAllowListGuardTests`, `McpSchemeIsolationTests`): release, file, discard,
download, preview, read filings, send, or read or change settings (model, owner details, speech, tokens). The MCP code reaches the
application only through `McpDraftGateway` with five requests: `CreateOrderCommand`, `ReviseOrderCommand`, `GetOrdersQuery`,
`GetOrderQuery`, `GetDraftQuery`.

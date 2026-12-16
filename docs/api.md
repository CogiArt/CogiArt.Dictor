# Pennino API contract

Base: `http://127.0.0.1:5090`. JSON in camelCase; enums are strings with their C# names (`"AwaitingRelease"`, `"Verbatim"`).
Times are UTC ISO 8601 (`2026-12-16T22:57:07.123Z`). Ids are GUIDs.

## Rules for every route below

- **Session**: every route except `api/session*` needs the owner session cookie (`pennino_session`). Without it: `401`, empty body,
  never a redirect.
- **Writes** (`POST`, `PUT`, `DELETE`) need the header `X-Pennino-Request: 1`. Without it, or when the browser marks the request
  cross-site (`Sec-Fetch-Site: cross-site`): `403`, empty body.
- **Refusals** carry `{"code": "<code>"}` with these statuses:

| Code | Status | Meaning |
|---|---|---|
| `notFound` | 404 | Unknown order or draft (on commands; plain GETs answer an empty 404) |
| `unknownTemplate` | 400 | `templateKey` is not one of `GET api/templates` |
| `emptyText` | 400 | The owner's text is empty or blank |
| `hashMismatch` | 409 | The `sha256` sent with a release is not the hash of the draft's Word bytes |
| `notReleasable` | 409 | The draft is not `AwaitingRelease` (superseded, discarded, already released) |
| `notDiscardable` | 409 | The draft is not `AwaitingRelease` |
| `orderReleased` | 409 | The order is released; it takes no further round |
| `roundConflict` | 409 | Another revision of the same order was stored first; reload and try again |
| `noModel` | 409 | The order asks for the model (`useModel`) and no model is configured; nothing was stored |
| `modelFailed` | 502 | The model call failed; `reason` is the failure kind (below); nothing was stored |
| `invalidBaseUrl` | 400 | Model settings: the base URL is not an absolute http/https URL (or has user info, query or fragment) |
| `invalidModelName` | 400 | Model settings: the model name is empty or longer than 200 characters |
| `unknownPreset` | 400 | Model settings: `preset` is not `deepseek`, `openai`, `local` or `custom` |

The refusal body is `{"code": "...", "reason": null}`; `reason` is set only for `modelFailed`, to one of the failure kinds
`Unauthorized` (401/402/403, also a missing key), `NotFound` (wrong model name or URL), `RateLimited`, `Unreachable`, `Timeout`,
`ProviderError`, `EmptyAnswer`, `KeyUnreadable` (the stored key cannot be decrypted, for example after the key ring changed: enter
the key again). The provider's own error text is never passed on.

- **Validation**: a text over 20000 characters or a field over 2000 characters is `400` with an ASP.NET `ProblemDetails` body
  (`{"title": ..., "errors": {...}}`), not `{"code"}`. An order or revision body over 256 KB is `413`.

## Templates

`GET api/templates` → `200`

```json
[{ "key": "letter-de", "nameKey": "templates.letterDe.name", "descriptionKey": "templates.letterDe.description" }]
```

## Orders

`POST api/orders` → `201` (Location `/api/drafts/{id}`), body = **Draft** (below)

```json
{
  "templateKey": "letter-de",
  "subject": "Kündigung Mietvertrag",
  "sender": "Hans Muster\nBahnhofstrasse 1\n8001 Zürich",
  "recipient": "Vermietung AG\nSeestrasse 5\n8002 Zürich",
  "place": "Zürich",
  "salutation": "Sehr geehrte Damen und Herren",
  "closing": "Freundliche Grüsse",
  "signature": "Hans Muster",
  "useModel": false,
  "text": "# Kündigung\n\nHiermit kündige ich **fristgerecht** ..."
}
```

- All fields except `templateKey` and `text` are optional (missing or null = empty). Multi-line fields use `\n`.
- `place` empty: the configured place (`Letter:Place`), or the date alone.
- `useModel: false`: `text` is the letter body as typed (Markdown dialect below); subject, salutation and closing come from the form.
- `useModel: true`: `text` is the order for the model; the model writes the body, and subject, salutation and closing where the
  form left them empty (a non-empty form value always wins). The order text, the recipient and the form fields go to the configured
  model in clear. Errors: `noModel` (409), `modelFailed` (502). A model answer cut at the token limit or without readable
  `Subject:` header gives a verbatim draft with `composeWarning` `ModelTruncated` or `ModelFormat` (status 201).
- The call is synchronous: it composes, renders, validates and converts the preview before it answers (about 2 s; the first
  preview after a start up to about 11 s).

`GET api/orders` → `200`, newest first

```json
[{
  "id": "…", "createdUtc": "…", "subject": "…", "templateKey": "letter-de", "useModel": false,
  "state": "Open", "currentRound": 1,
  "latestDraft": { "id": "…", "round": 1, "state": "AwaitingRelease", "createdUtc": "…", "previewAvailable": true }
}]
```

Order `state`: `Open` | `Released`.

`GET api/orders/{id}` → `200` or `404`

```json
{
  "id": "…", "createdUtc": "…", "templateKey": "letter-de",
  "subject": "…", "sender": "…", "recipient": "…", "place": "…", "salutation": "…", "closing": "…", "signature": "…",
  "useModel": false, "state": "Open", "currentRound": 2,
  "messages": [{ "round": 1, "text": "…", "createdUtc": "…" }, { "round": 2, "text": "…", "createdUtc": "…" }],
  "drafts": [{ "id": "…", "round": 1, "state": "Superseded", "createdUtc": "…", "previewAvailable": true },
             { "id": "…", "round": 2, "state": "AwaitingRelease", "createdUtc": "…", "previewAvailable": true }]
}
```

`POST api/orders/{id}/messages` (revise) → `201`, body = **Draft** of the new round

```json
{ "text": "…", "subject": null, "sender": null, "recipient": null, "place": null,
  "salutation": null, "closing": null, "signature": null, "useModel": null }
```

- `text` is required (blank = `emptyText`). Verbatim order: `text` is the complete new body. Model order: `text` is the change
  request; the model also gets all earlier texts and the previous draft.
- Every other field is optional; `null` or missing keeps the stored value, a string (also `""`) replaces it.
- The draft that awaited release so far becomes `Superseded`. Errors: `notFound`, `orderReleased`, `roundConflict`, `emptyText`,
  `noModel`, `modelFailed`.

## Drafts

**Draft** (answer of `GET api/drafts/{id}`, of `POST api/orders`, of a revision and of a discard):

```json
{
  "id": "…", "orderId": "…", "round": 1, "state": "AwaitingRelease", "createdUtc": "…",
  "composedBy": "Verbatim", "composeWarning": "None",
  "subject": "…", "salutation": "…", "closing": "…", "body": "<Markdown>",
  "sha256": "<64 lower-case hex>", "sizeBytes": 6543,
  "previewAvailable": true, "filingId": null
}
```

- `state`: `AwaitingRelease` | `Released` | `Superseded` | `Discarded`.
- `composedBy`: `Verbatim` | `Model`. `composeWarning`: `None` | `ModelFormat` (the model answer could not be read; the draft is the
  owner's text verbatim) | `ModelTruncated` (the model answer was cut at its length limit; the draft is the owner's text verbatim).
- `sha256` is the hash of exactly the Word bytes that a release files. Show it (or its start) to the owner and send it back with the
  release.
- `filingId` is set once the draft is released.
- There is **no route for the Word bytes of a draft**; they leave Pennino only after the release, through `api/filings/{id}/download`.

`GET api/drafts/{id}/preview.pdf` → `200 application/pdf`, or `404` (unknown draft, discarded draft, or no preview because the
conversion failed: `previewAvailable: false`).

`POST api/drafts/{id}/release` → `200`, body = **Filing**

```json
{ "sha256": "<the hash shown with the draft, any case>" }
```

Errors: `notFound` (404), `notReleasable` (409), `hashMismatch` (409). A release marks the draft and its order `Released`.

`POST api/drafts/{id}/discard` (no body) → `200`, body = **Draft** with `state: "Discarded"`. Errors: `notFound`, `notDiscardable`.
The order stays `Open`; a revision makes a new draft.

## Filings

**Filing** (`GET api/filings`, newest first, and the answer of a release):

```json
{ "id": "…", "draftId": "…", "orderId": "…", "subject": "…",
  "fileName": "Kündigung-Mietvertrag_2026-12-16.docx", "sha256": "…", "sizeBytes": 6543, "filedUtc": "…" }
```

`GET api/filings/{id}/download` → `200 application/vnd.openxmlformats-officedocument.wordprocessingml.document`,
`Content-Disposition: attachment; filename=…; filename*=UTF-8''…`; or `404`. The bytes are the stored released bytes; their SHA-256
equals the filing's `sha256` (checked on every download).

File name: the subject with every character that is not a letter or digit replaced by `-` (runs collapsed, at most 80 characters),
`_`, the local date `yyyy-MM-dd`, `.docx`; without a usable subject `Brief_<date>.docx`.

## Markdown dialect (verbatim body and model answer)

`#`/`##`/`###` headings, `**bold**`, `*italic*`, `__underline__`, `- ` bullet lists, `1. ` numbered lists, pipe tables (header row,
`|---|` separator), a line `---pagebreak---`, blank line = new paragraph. A paragraph that starts with a number and a dot becomes a
numbered list; write `16\. Dezember` to keep it text.

## Model settings

`GET api/settings/llm` → `200`

```json
{
  "configured": true, "providerKind": "openAiCompatible", "preset": "deepseek",
  "baseUrl": "https://api.deepseek.com/", "modelName": "deepseek-chat", "hasKey": true,
  "presets": [
    { "key": "deepseek", "nameKey": "settings.llm.presets.deepseek", "baseUrl": "https://api.deepseek.com/", "modelName": "deepseek-chat", "requiresKey": true },
    { "key": "openai", "nameKey": "settings.llm.presets.openai", "baseUrl": "https://api.openai.com/v1/", "modelName": "gpt-4.1-mini", "requiresKey": true },
    { "key": "local", "nameKey": "settings.llm.presets.local", "baseUrl": "http://127.0.0.1:11434/v1/", "modelName": "llama3.1", "requiresKey": false }
  ]
}
```

Not configured: `configured: false`, `preset`, `baseUrl`, `modelName` are `null`, `hasKey: false`, `presets` as above. The key is
never part of any answer.

`PUT api/settings/llm` → `200`, body = the same shape as `GET`

```json
{ "preset": "deepseek", "baseUrl": "https://api.deepseek.com", "modelName": "deepseek-chat", "apiKey": "sk-..." }
```

- `preset`: `deepseek` | `openai` | `local` | `custom` (missing or null = `custom`). The server does not copy URL or model from the
  preset; the UI fills them in.
- `baseUrl`: absolute `http` or `https`; local and private addresses are allowed (for example `http://127.0.0.1:11434/v1`). It is
  stored with a trailing slash; the call goes to `<baseUrl>chat/completions`.
- `apiKey`: **missing or `null` keeps** the stored key (only while scheme, host and port of `baseUrl` stay the same; a new host
  without a new key drops the stored key, `hasKey` becomes `false`), **`""` removes** it, any other value replaces it. Stored encrypted (Data
  Protection, key ring `%LOCALAPPDATA%\Klacks.Pennino\keyring`). Max 1000 characters.
- Errors: `unknownPreset`, `invalidBaseUrl`, `invalidModelName` (400). The body is limited to 16 KB.

`DELETE api/settings/llm` → `200`, body = the not-configured shape. Orders with `useModel: true` then answer `noModel`.

`POST api/settings/llm/test` (no body) → `200` `{ "ok": true, "error": null }` or `{ "ok": false, "error": "<failure kind>" }`
(kinds as above), after at most 30 s. `409 noModel` when nothing is configured. One tiny call (16 output tokens).

# F5 PowerPoint: plan (2026-12-18)

**Status (2026-12-18):** Tasks 1–13 done (see HANDOFF row "F5 PowerPoint"); Task 14, the owner's visual check in Microsoft PowerPoint, is open (the decks opened in PowerPoint by automation without error).

Goal: a free order like "Mach mir fünf Folien für das Team-Meeting: Ergebnisse Q4, drei Massnahmen, nächste Schritte, mit
Sprechernotizen" produces a `.pptx` draft with PDF preview, revision rounds, release bound to SHA-256 and filing, exactly like Word,
Excel and Markdown today. Last slice of the owner's order (F1 Word+Markdown, bar, dictation, attachments, Excel, **PowerPoint**).
The closest analogue is F4 (`docs/plans/2026-12-17-excel-f4.md`, HANDOFF row "F4 Excel"); this plan follows its patterns and names
only what differs.

**Parallel work:** while this plan was written another session was changing the sheet code in the same tree (uncommitted edits in
`TemplateFieldNames`, `SheetColumn`, `SheetAnswerReader`, `SheetCalculator`, `SheetLimits`, a new `ColumnProduct`). Re-read
`PlanAnswerParser`, `TemplateFieldNames`, `TemplateCatalog` and `DraftPipeline` on `origin/main` before Task 1; do not stage their files.

## Decisions taken in this plan (record in HANDOFF when built)

- **The model never writes a file format.** It answers with typed JSON (template `slides`); the server builds the deck. Same strict
  validation as F1/F4: unknown keys dropped, types and limits checked, one repair round with the English error, then
  `502 modelFailed` / `InvalidAnswer` (nothing stored, never a wrong deck).
- **Library: the already referenced `DocumentFormat.OpenXml` 3.1.1 (MIT), no new package.** PresentationML is in the same package
  (`PresentationDocument`, `SlidePart`, `SlideMasterPart`, `NotesMasterPart` are present by name in the referenced
  `lib/net8.0/DocumentFormat.OpenXml.dll`; Task 1 compiles against them before anything else). `NoSendCodeGuardTests` allow-list
  unchanged. **Deviation from the design note** (`docs/design-free-order-2026-12-17.md` names ShapeCrawler for F5), like F4's
  deviation from ClosedXML: ShapeCrawler was not evaluated; its licence and its transitive and native packages were not checked and
  are not stated here. Only if the OpenXml route fails (Task 1 shows it cannot produce a deck that the validator and LibreOffice
  accept) is ShapeCrawler checked at the source, including every transitive and native package, and the allow-list changed
  deliberately with the reason in its summary.
- **No images in v1, also no logo.** `OwnerProfile` has no logo field; a logo needs upload, image sniffing, size limits, storage
  and an image part in the master: not trivial. Later slice.
- **No hyperlinks, macros, external references, media, OLE or actions** (see Safety).
- **Speaker notes are not in the LibreOffice PDF** (Impress exports slides only). The owner must not release text he never saw, so
  the draft card shows the deck outline with the notes of every slide (Task 9).

## Template `slides`

Catalogue entry in `TemplateCatalog` (key `TemplateKeys.Slides = "slides"`, format `DraftFormat.Pptx`, not verbatim, fallback
file name `Präsentation`; `FilingFileName` keeps letters with umlauts). Required fields `title`, `slides`; optional `subtitle`. No
body (like `sheet`): a body in the answer is ignored.

```json
{
  "action": "draft", "templateKey": "slides", "language": "de",
  "fields": {
    "title": "Ergebnisse Q4 2026",
    "subtitle": "Team-Meeting, 12. Januar 2027",
    "slides": [
      { "layout": "title", "title": "Ergebnisse Q4 2026", "subtitle": "Team-Meeting", "notes": "Begrüssung, Ziel der Sitzung." },
      { "layout": "section", "title": "Rückblick" },
      { "layout": "bullets", "title": "Was gut lief",
        "bullets": [ { "text": "Umsatz über Plan", "level": 0 }, { "text": "+8 % gegenüber Q3", "level": 1 }, "Zwei neue Kunden" ],
        "notes": "Zahlen aus dem Monatsbericht nennen." },
      { "layout": "twoColumn", "title": "Vorher und nachher",
        "left":  { "heading": "Vorher",  "bullets": ["Manuelle Planung"] },
        "right": { "heading": "Nachher", "bullets": ["Automatische Vorschläge"] } },
      { "layout": "table", "title": "Kennzahlen",
        "columns": ["Monat", "Umsatz", "Kunden"],
        "rows": [ ["Oktober", "CHF 120'000", "41"], ["November", "CHF 131'500", null] ] },
      { "layout": "closing", "title": "Danke", "subtitle": "Fragen?" }
    ]
  }
}
```

One **flat slide record** (no polymorphic converter; the stored `fields.slides` is the checked answer shape, normalised, and goes
back to the model on a revision through `<previous_draft>` exactly as sheets do):

| Member | Type | Allowed on | Required on |
|---|---|---|---|
| `layout` | `title` \| `section` \| `bullets` \| `twoColumn` \| `table` \| `closing` | all | all |
| `title` | string | all | all |
| `subtitle` | string | `title`, `section`, `closing` | — |
| `bullets` | array of bullet | `bullets` | `bullets` (≥ 1) |
| `left`, `right` | `{ "heading"?: string, "bullets": [bullet] }` | `twoColumn` | `twoColumn` (each ≥ 1 bullet) |
| `columns` | array of strings (headers) | `table` | `table` |
| `rows` | array of rows, each exactly one string or `null` per column | `table` | `table` (≥ 1 row) |
| `notes` | string (speaker notes, plain text, paragraphs separated by `\n`) | all | — |

- A **bullet** is `{ "text": string, "level": 0 | 1 }` or a plain string (shorthand for level 0). Stored normalised as objects.
- A known member on a layout that does not allow it (for example `bullets` on a `section` slide) is a **validation error**, not
  silently dropped: dropped content would be a silently wrong deck.
- Table cells are **text only** (`string` or `null`; a JSON number is refused with "write numbers as formatted text, for example
  \"CHF 1'200\""). The server computes nothing in a deck; amounts in a table are the model's text (said in the catalogue entry and
  the prompt). Open decision D6.
- `title` slide only at position 1, `closing` only at the last position, each at most once; otherwise an error. When the first slide
  is not `title`, the server prepends one from the deck `title`/`subtitle` (open decision D4).
- All texts pass `SafeText.Clean` (control and format characters out, lone surrogates → U+FFFD) in the reader and
  `XmlTextSanitizer.Clean` in the renderer, like docx/xlsx. No Markdown in slide texts: `**`, `#`, `[x](y)` stay literal characters
  (the prompt says "plain text only").

**Limits** (new `SlideLimits` in `Domain/Constants`, one file, names carry the unit):

| Limit | Value |
|---|---|
| slides per deck (after a prepended title slide) | 20 |
| deck title / slide title | 80 characters |
| subtitle | 160 |
| bullets per `bullets` slide | 6 (level 1 counts) |
| bullets per column of `twoColumn` | 5; column heading 60 |
| bullet text | 160 (`bullets`), 120 (`twoColumn`) |
| table | 2–5 columns, 1–6 data rows, header 40, cell 40 characters |
| notes per slide | 800 characters |

The limits are chosen so that the smallest font step of each layout (see Rendering) always fits its box; the worst-case sample
(Task 11) proves it.

## Output budget (planning call)

`LlmPlanDefaults.MaxTokens` is 4000 for the one planning call, and the template is not known before the call. A deck of 8 slides
with three to five bullets and two-sentence notes is about 5–7 k characters of JSON (≈ 2 k tokens): fits. A deck at the limits
(20 slides, 6 × 160-character bullets, 800-character notes) is ≈ 40 k characters: does not fit 4000 tokens and would end in the
truncation retry. Plan:

- Prompt: "usually 5 to 12 slides, at most 20; notes at most three sentences per slide".
- `LlmOrderPlanner.TruncatedError` becomes "The answer was cut at the length limit. Write a shorter body, fewer rows or fewer or
  shorter slides." (the constant is compared by `LlmFailureKinds`; keep it one constant).
- Open decision D5: raise `MaxTokens` for every planning call.

## Rendering (`Infrastructure/Documents/PowerPointDeckRenderer`)

Written with PresentationML in code (no template file), deterministic like the Word and Excel renderers.

**Package:** `presentation.xml` (16:9, `sldSz` 12 192 000 × 6 858 000 EMU, `notesSz` portrait), one slide master, six slide layouts
(Title, Section, Title and Content, Two Content, Title Only (for tables), Closing), one theme part for the master, presProps,
viewProps, tableStyles (empty list, no default style id used), a notes master with its own theme part (only when a slide has
notes), notes slides for slides with notes, core properties via `CorePropertiesXml` (title only, no author). Fixed relationship
ids, `sldId` from 256, master and layout ids from 2147483648 and unique across them, `DeterministicZip.Normalize` (same input and
clock → same bytes). Every result passes a new `OpenXmlValidationGate.EnsureValidPresentation` (Office 2019, 0 errors).

**Real master and layouts with placeholders** (not free text boxes): slides use placeholder shapes (`ph type="title"`,
`ctrTitle`, `subTitle`, `body idx`, `sldNum`) that inherit position and style from their layout, so the owner can edit the deck
and apply another design in PowerPoint. Tables are a `graphicFrame` with `a:tbl` on the Title Only layout, formatted **explicitly
per cell** (header fill and bold white text, banded rows, thin borders) without a `tableStyleId`, because a built-in style id has no
part behind it and LibreOffice may not draw it.

**Theme "Pennino"** (colours from the shell circle `Klacks.Pennino.Shell/frontend/circle.css`):

| Role | Colour |
|---|---|
| accent1 (rule under titles, table header, bullets) | `#7D5FC4` |
| accent2 / dk2 (title slide background, section titles) | `#6A4EAE` |
| dk1 (text) | `#1F1F1F` |
| lt1 (background) | `#FFFFFF` |
| lt2 (section background, banded rows) | `#F4F1FA` |
| muted text (slide number) | `#3A3A3A` |

- Title slide: background `#6A4EAE`, title 44 pt and subtitle 24 pt white, left aligned. Section: background `#F4F1FA`, 0.25 in
  accent bar at the left, title 40 pt `#6A4EAE`. Content layouts: white, title 32 pt `#1F1F1F` with a 4 pt `#7D5FC4` rule below,
  slide number 12 pt bottom right (`a:fld type="slidenum"`, the only field). Closing: like the title slide.
- A test computes the WCAG contrast of every text/background pair of the theme (≥ 4.5 : 1).
- **Fonts:** major and minor font `Calibri` (open decision D3). LibreOffice substitutes the metric-compatible Carlito (on this PC
  Calibri is not installed; Carlito and Liberation are), so line breaks in the preview match PowerPoint on a machine with Calibri.
  The LibreOffice test asserts that the preview PDF embeds Carlito (PdfPig font names), not an unrelated fallback.

**Fit (open decision D10):** the server does not measure text. `SlideTextFit` estimates lines per box from the character count
with a conservative average glyph width (0.55 em) and picks the largest font step that fits: bullets 24 → 20 → 18 → 16 pt (level 1
four points smaller), two-column 22 → 18 → 16, table 16 → 14 → 12, titles fixed (limits keep them on two lines). Body boxes also get
`a:normAutofit` without a `fontScale`, so PowerPoint shrinks when the owner later adds text; when the computed size fits,
LibreOffice does not shrink (to be confirmed on the worst-case sample).

**Notes:** a notes slide per slide with notes: slide image placeholder plus a body placeholder with one paragraph per `\n` line.

## Safety

- No `a:hlinkClick` / `a:hlinkHover`, no `TargetMode="External"` relationship in any part, no action settings, no media, image, OLE,
  VBA or custom XML parts; content type of the main part is `presentationml.presentation.main+xml` (never the macro-enabled
  `slideshow`/`macroEnabled` types). Read-back test over every part of the package (Task 6).
- Text is only ever written as `a:t` runs (never as a field other than the server's own `slidenum`).
- The PDF preview has no link annotations: LibreOffice could turn URL-looking text into links on export; a LibreOffice test with a
  bullet `https://example.com` asserts zero `/Link` annotations in the PDF (PdfPig). If it fails, the renderer breaks URL detection
  (for example a zero-width non-joiner after `://`) and documents it.
- Prompt: slide texts are plain text; attachments and quoted text stay data (existing rules apply unchanged).

## Preview

`LibreOfficePreviewConverter.ConvertibleExtensions` gains `.pptx`; LibreOffice picks the Impress import by the extension, one PDF
page per slide, same one-at-a-time lock and 60 s timeout. A failed preview leaves a draft without preview, as today. pdf.js shows the
PDF unchanged. The draft card note: "Die Vorschau ist nicht PowerPoint: Schriften und Umbrüche können leicht abweichen.
Sprechernotizen stehen nicht in der Vorschau, sondern in der Gliederung darunter."

## Revisions

Stored `fields` = the normalised slides; `<previous_draft>` carries template, fields JSON and the (empty) body, so the deck appears
once. "Folie 3 kürzer, und eine Folie zu den Kosten dazu" applies to the previous deck. Prompt sentence: keep the slides the owner did
not ask to change.

## MCP

- `McpToolCatalog` `create_draft.template` enum adds `slides`; verbatim with `slides` is refused like `sheet` (`VerbatimAllowed`
  false).
- `McpServerTexts`: server instructions and the `get_draft` description name "presentation (PowerPoint)" and say a deck comes back
  as a text outline.
- `get_draft` for a `Pptx` draft (open decision D8): `body` = a server-built plain-text outline (`SlideOutline.Write(fields)`, in
  Application: `1. <title>`, subtitle, bullets as `- ` / `  - `, table rows as `cell | cell`, `Notes: …`), cut by
  `McpResultCap.CutAtParagraph`; `fields` without `slides` (title and subtitle only). Never the file, never the SHA. The outline is
  built in the view only; it is not stored as `draft.Body` (would double the deck in `<previous_draft>`).

## i18n (de/en), help, privacy, docs

- `templates.slides.name` "Präsentation" / "Presentation", `templates.slides.description` "PowerPoint-Folien mit
  Sprechernotizen; Pennino gestaltet die Folien selbst" / English equivalent.
- `draft.format-pptx` "PowerPoint", `draft.slide-count` / `-value` "Folien: {{slides}}", `draft.preview-not-powerpoint`,
  `draft.outline-title` "Gliederung", `draft.notes-label` "Sprechernotizen".
- Help page: what a deck contains (six layouts, notes, no pictures, no links), the preview note.
- Privacy: `privacy.storage-files` and `privacy.retention-dropped` add PowerPoint. No new data flow (the order and attachments
  already go to the model; notes come from the model), so no new section.
- README "Was Pennino kann": a PowerPoint bullet; remove "(PowerPoint kommt später)". `docs/api.md`: template list, `format`
  `Pptx`, media type `application/vnd.openxmlformats-officedocument.presentationml.presentation`, file name `.pptx`, a section
  "PowerPoint drafts (template `slides`, F5)" like the Excel one, MCP `get_draft` outline. `docs/mcp-setup.md` if it lists formats.

## Tasks (in order; each ends with its tests green; commits per task on `main` of this repo)

1. **Spike, kept as the renderer's start** — `Infrastructure/Documents/PowerPointDeckRenderer.cs` (title slide only, master, one
   layout, theme, core properties, deterministic zip), `OpenXmlValidationGate.EnsureValidPresentation`, test
   `Documents/PowerPointDeckRendererTests` (validator 0 errors, LibreOffice converts it to a 1-page PDF). Stop and report if this
   fails (then the library decision D1 reopens).
2. **Domain** — `DraftFormat.Pptx = 3`, `DraftFileKind.Pptx = 4` (appended, stored as int: no migration), `TemplateKeys.Slides`,
   `FileExtensions.Pptx`, `SlideLimits`, enum `SlideLayout` (one type per file).
3. **Exhaustive switches** — `DraftFiles` (three switches), `DocumentMediaTypes` (`Pptx` + `Of`), `LocalFileStore` (extension list
   and key regex `pptx`), `LibreOfficePreviewConverter.ConvertibleExtensions`. Tests: store accepts and refuses keys, media type per
   format, preview converter accepts `.pptx`.
4. **Resources + reader** — `Application/Resources/SlidePlan.cs`, `SlideBullet.cs`, `SlideColumn.cs` (left/right), JSON converter
   for the bullet shorthand if needed (`SlideBulletJsonConverter`), `Application/Services/SlidesAnswerReader.cs` (all rules of the
   schema table, layout members, order of title/closing, prepend rule, limits, `SafeText.Clean`), `TemplateFieldNames` (slide
   names), `DraftFields.Slides` and `Subtitle`. Tests `Application/SlidesAnswerReaderTests`: every layout ok; every member on a
   wrong layout; missing required member; bullet shorthand normalised; level 2 refused; every limit at and over the edge; title not
   first / closing not last / twice; prepended title slide; table row length; number cell refused; unknown keys dropped; control
   characters removed.
5. **Parser + catalogue + prompt** — `PlanAnswerParser` (call the reader when `slides` is used; the no-body branch becomes
   `Format is Xlsx or Pptx`; `IsMissing` for `Slides`), `TemplateCatalog` entry (model description with the schema in one
   paragraph, like `sheet`), `Knowledge/plan-order.md` (remove "PowerPoint is not available yet", add section "Slides
   (PowerPoint)": when to use it, plain text only, 5–12 slides, notes at most three sentences, no invented numbers, table cells as
   formatted text, title and closing slide rules), `LlmOrderPlanner.TruncatedError`. Tests: `PlanAnswerParserTests` (slides answer
   end to end, body ignored), `PlanPromptTests` (flip the "not available yet" test into "offers PowerPoint through the slides
   template"), catalogue/`Responses` tests and `PlanAnswers` fixture.
6. **Renderer, full** — `PowerPointDeckRenderer` plus helpers, one type per file: `PowerPointTheme` (colour and font scheme),
   `PowerPointMaster` (master + six layouts), `PowerPointSlideWriter` (per layout), `PowerPointTableWriter`, `PowerPointNotesWriter`,
   `SlideTextFit`, `PowerPointIds`; `IDeckRenderer` in `Application/Interfaces`; registration in `DocumentServicesSetup`. Golden
   read-back tests with `PresentationDocument.Open`: slide count and layout name per slide; title, subtitle, bullet texts and levels
   in order; two columns left/right; table cell texts, header fill, no `tableStyleId`; notes slide text per slide and none for slides
   without notes; slide number field present; font size step chosen for a short and a worst-case slide; same input and clock →
   same SHA-256; validator 0 errors; **safety read-back** over every part: no `hlinkClick`/`hlinkHover`, no external relationship,
   no media/image/OLE/VBA parts, main content type not macro-enabled; XML-illegal characters removed; theme contrast ≥ 4.5 : 1.
7. **Pipeline** — `DraftPipeline` branch `Pptx` (body empty, `WithPreviewAsync(..., DraftFileKind.Pptx, deck, FileExtensions.Pptx)`).
   API tests (`FreeOrderApiTests` with a scripted plan): order → `slides` draft → preview → release (SHA) → filing download with the
   PowerPoint media type and `.pptx` name; revision shows the previous slides in `<previous_draft>`; discard deletes the `.pptx`.
8. **LibreOffice tests** (`Preview/LibreOfficePreviewConverterTests`, skipped without soffice as today) — sample deck → PDF with
   one page per slide, titles in the PDF text, Carlito embedded, no `/Link` annotation for a URL-looking bullet.
9. **UI** — `draft-format.type.ts` (`'Pptx'`), `FORMAT_ICONS` (`faFilePowerpoint`), `FORMAT_LABEL_KEYS`, `slide`/`slide-bullet`
   interfaces in `domain/models/orders`, `DraftFields.slides`; draft card: slide count instead of total, preview note (replace the
   Excel/Word ternary at `draft-card.component.html` line 136 with a per-format key map), **outline with notes** (numbered titles,
   bullets, table as a small table, notes under each slide), using global style tokens only; check what `/w` shows for `Xlsx` and
   do the same for `Pptx`. Specs: chip, slide count, outline renders notes and never HTML (text binding only), preview note per
   format. i18n de/en keys above; help texts.
10. **MCP** — catalogue enum, server texts, `SlideOutline` (Application) and the `Pptx` branch in `McpViews.Draft`. Tests:
    `McpToolCallHandlerTests`/`McpToolsApiTests` (`create_draft` with `template: "slides"` accepted, verbatim refused, `get_draft`
    returns the outline in `body`, no `slides` in `fields`, no hash; outline cut at the cap).
11. **Samples** — `SampleOutputWriter` (explicit test) writes `docs/samples/sample-slides.pptx` and `.pdf` from `SampleDecks`: the
    **worst case at the limits** (6 bullets × 160 characters with level-1 bullets, two columns full, a 5 × 6 table with 40-character
    cells, every layout, notes) plus one ordinary deck. Look at the PDF: nothing overflows a box, colours as specified.
12. **Docs** — README, `docs/api.md`, help/privacy texts (Task 9), HANDOFF row "F5 PowerPoint" with checks and what was not verified.
13. **Live check** (one model call, owner's configured model, key never printed): "Mach mir fünf Folien für das Team-Meeting:
    Ergebnisse Q4 (Umsatz CHF 1.2 Mio, Ziel 1.1 Mio), drei Massnahmen für Q1, nächste Schritte. Mit Sprechernotizen." → `slides`,
    five or six slides, notes present, preview 200 `application/pdf`, release and download SHA = draft = filing, downloaded file
    converted by LibreOffice headless (own scratch profile). Record time and whether a retry happened. Discard or leave the order and
    say which in HANDOFF.
14. **Owner check (required before F5 counts as done):** open `docs/samples/sample-slides.pptx` and the live file in **Microsoft
    PowerPoint** on a PC that has it (not on this PC): no repair prompt, layouts editable, "Design" change works, notes visible. The
    validator and LibreOffice cannot catch PowerPoint's repair prompt.

Checks per task: `dotnet test` (full run at Tasks 6, 7, 10), `ng test`, `ng lint`, `npm run build` (CSP check) at Task 9; guards
(copyright, one type per file, NoSendCode, outbound HTTP, process start, release access, MCP allow-lists) stay green with unchanged
allow-lists.

## Open decisions (each with a recommendation)

| # | Question | Recommendation |
|---|---|---|
| D1 | Library: OpenXml only, or ShapeCrawler as in the design note? | **OpenXml only** (no new package, deterministic, same gate as docx/xlsx). ShapeCrawler only if Task 1 fails, after a licence check of it and every transitive/native package at the source. |
| D2 | Slide size | **16:9** (PowerPoint's default since 2013, beamers and screens). |
| D3 | Font | **Calibri** as in docx/xlsx: LibreOffice uses the metric-compatible Carlito, so preview and PowerPoint break lines alike. Alternatives: Carlito (exact preview, but a recipient's PowerPoint usually lacks it and falls back with other metrics) or Liberation Sans (Arial metrics, looks plainer). |
| D4 | First slide is not `title` | **Server prepends** a title slide from deck `title`/`subtitle` (deterministic, saves a repair call). Alternative: validation error. |
| D5 | Output budget | **Raise `LlmPlanDefaults.MaxTokens` to 8000 for every planning call** after checking the output cap of each preset (DeepSeek, OpenAI, local); a larger cap costs nothing when the answer is short. Until decided, 4000 stays and big decks hit the truncation retry. |
| D6 | Table cells | **Text only** (`string`/`null`); the model formats numbers ("CHF 1'200"). A deck computes nothing; computing belongs in `sheet`. |
| D7 | Where the owner sees speaker notes | **Outline with notes in the draft card** under the preview. Alternative: export notes pages into the PDF (LibreOffice can, but doubles the pages and mixes slides and notes). |
| D8 | MCP `get_draft` for a deck | **Server-built text outline in `body`, `fields` without `slides`**, built only in the view. Alternative: `fields.slides` as JSON (like sheets), which is not the "text outline" asked for. |
| D9 | Logo | **Not in v1** (no logo in "Meine Angaben"; needs upload, checks, storage). Later slice together with images. |
| D10 | Overflow | **Font steps from a conservative estimate plus `normAutofit`**, limits sized for the smallest step, proven by the worst-case sample. Alternative: one fixed size with much tighter limits (simpler, but short decks look sparse). |
| D11 | Member on the wrong layout | **Validation error** (one repair round), never silently dropped. |
| D12 | Template name | Key `slides`; German "Präsentation", English "Presentation"; fallback file name `Präsentation`. |

## Not in F5

Images and logo, charts, SmartArt, transitions and animations, hyperlinks, slide import from an attached `.pptx` ("mach die Folien wie
diese hier", later with F2 attachments: today `.pptx` is not an accepted attachment type), themes chosen by the owner, 4:3, speaker
notes in the PDF.

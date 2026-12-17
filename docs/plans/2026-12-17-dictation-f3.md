# F3 Dictation: plan (2026-12-17)

**Owner (2026-12-17, Slack): Pennino writes on its own, on instruction — not only dictation.** The microphone is one more input
for the same instruction: speech → text → the planning call writes the document. It never just types out what was said; verbatim
stays the exception switch it is today.

## Dependency

Speech recognition, the name list (glossary) and the AI correction of transcripts are being extracted from Distill into
**Klacks.Common** on PC 2 (hand-off `docs/superpowers/handoffs/2026-12-17-klacks-common-shared-settings.md` in the super repo).
Pennino does **not** copy Distill's speech code meanwhile; F3 starts when Klacks.Common's speech module is ready and integrates it.
Until then the mic button stays disabled ("kommt bald").

Distill's path for reference (read-only): UI `infrastructure/media/audio-capture.service.ts` (ScriptProcessorNode, 16 kHz request
with fallback + resampling, WAV), `microphone-access.service.ts`, `application/speech/microphone-test.service.ts`; API
`SpeechController` (`api/speech`), `TranscribeSpeechCommandHandler`, `SpeechTranscriptRefiner`, `SpeechGlossaryController`.

## Flow in Pennino

1. Mic button in the bar (and in `/w`): press to record, press again (or speech pause) to stop; recording state visible on the bar
   and on the circle.
2. WAV goes to Pennino's API, which transcribes via the provider set in the shared speech settings (cloud model or local Klacks.Stt).
3. The transcript appears in the input field **editable**; the owner sends it (or a setting "send after dictation" — off by default).
4. Sending is exactly the typed path: order or revision, planning call, draft or follow-up question.

## Shell (from `docs/research-mic-in-tauri-2026-12-17.md`)

- `on_permission_request` on the bar and `/w` windows: microphone → allow, everything else → deny. The navigation lock already
  keeps these windows on the server origin. Strict origin check later via `with_webview` + `webview2-com` if needed.
- WebView2 remembers a "Block" across restarts: add a tray/settings action "Mikrofon-Freigabe zurücksetzen".
- Windows privacy switch "desktop apps may use the microphone" off → detect the error and offer to open `ms-settings:privacy-microphone`
  (through a reserved navigation signal, the page has no IPC).
- macOS later: always set a handler (wry grants silently otherwise) + `NSMicrophoneUsageDescription`. Linux: WebKitGTK builds may lack
  WebRTC/GStreamer.

## Privacy

Recordings go only to the configured speech service, are not stored by Pennino after transcription, never logged. The privacy page
and the privacy line under the input say so.

## Before F3: the STT test

The name "Pennino" may be heard as "Pinocchio": ten test sentences with the name and typical order phrases through the chosen
provider; add "Pennino" to the name list if needed.

# Microphone (getUserMedia) in the Pennino Tauri shell - research 2026-12-17

Markers: [C] confirmed by source or docs I read, [I] inferred, not verified by running. Nothing was run in a webview. The DevKnowledge store was not consulted.

## What Distill does today
`Klacks.Distill.Ui/src/app/infrastructure/media/audio-capture.service.ts`: `getUserMedia({audio: {echoCancellation, noiseSuppression, autoGainControl, advanced:[voiceIsolation]}})`. It requests `new AudioContext({sampleRate: 16000})` and falls back to the default rate. Blocks come from a **ScriptProcessorNode**, not an AudioWorklet (its comment: a worklet needs a separate script file). `stop()` resamples to 16 kHz and `encodeWav` writes the WAV. Errors are sorted by name in `microphone-failure.helper.ts`: NotAllowedError/SecurityError = denied, NotFoundError/OverconstrainedError = no device, anything else = failed (e.g. NotReadableError). It also checks `isSecureContext` and `track.muted`. This code can be reused unchanged.

## 1. Does it work, is 127.0.0.1 secure?
- The Windows webview is WebView2 (Chromium). `getUserMedia` is supported; wry has a first-class Microphone permission kind mapped to `COREWEBVIEW2_PERMISSION_KIND_MICROPHONE` (wry 0.58.2 `src/webview2/mod.rs`) [C].
- The secure-context rule treats `127.0.0.0/8` as potentially trustworthy without conditions (W3C Secure Contexts, 3.1 step 4) [C]. `localhost` only if the UA resolves it to loopback. So `http://127.0.0.1:5090` is fine; `server_url.rs` already allows plain http only for loopback [C, code]. An https server origin is fine as well. Plain http to a non-loopback host would NOT be secure and `mediaDevices` would be undefined [I from spec]. Do not read the WebView2 kiosk blog as a counterexample: it is about non-loopback http.
- Tauri's CSP/capabilities apply to the app's own pages; the remote bar page has no IPC, which does not matter for `getUserMedia` [I]. The page's own CSP/Permissions-Policy still applies.

## 2. Permission handling
- **Default (no handler):** WebView2 shows its own browser-style permission prompt [C: wry returns `Default` -> "let WebView2 show default prompt"]. How that bubble renders in a 640x72 transparent frameless window is unknown [I].
- **Tauri 2.13.1 has the hook:** `WebviewWindowBuilder::on_permission_request(|webview, kind| -> PermissionResponse)` (also `WebviewBuilder` and `tauri::Builder`, in that precedence). Supported on Windows, macOS and Linux per its doc comment [C, `tauri-2.13.1/src/webview/webview_window.rs:475`, `webview/mod.rs`]. It needs no `unstable` feature on the window builder [C].
- **Limit:** the handler receives only `PermissionKind`, not the requesting origin [C]. "Only for the server origin" therefore rests on the existing `on_navigation` lock (`bar_signal::classify`, same origin only) plus `on_new_window -> Deny` [C, code]. Iframes of the same page are not distinguished [I]. Calling `webview.url()` inside the handler runs in a main-thread COM callback; I did not test it for deadlock, so prefer comparing against the configured server from `SettingsStore` [I].

Sketch (bar window; the answer window `text_window` should deny everything or get no microphone):

```rust
use tauri::webview::{PermissionKind, PermissionResponse};
WebviewWindowBuilder::new(app, BAR_LABEL, WebviewUrl::External(bar_url(&server)))
    // ...existing options...
    .on_permission_request(|_webview, kind| match kind {
        PermissionKind::Microphone => PermissionResponse::Allow,
        _ => PermissionResponse::Deny,
    })
    .build()?;
```

Strict origin check (only if needed): `window.with_webview(|wv| ...)` gives the Windows `PlatformWebview`; take `wv.controller().CoreWebView2()` and register your own `add_PermissionRequested` using `webview2-com` (0.39.1 is already transitive; it would become a direct dependency matching Tauri's `windows` version). In the handler read `args.PermissionKind()` and `args.Uri()`, compare the origin to the configured server, then `args.SetState(ALLOW or DENY)` [C: API exists, WebView2 docs list `get_Uri` = "origin of the web content that requests the permission"; the exact Rust wiring is [I]]. Two handlers on one webview both fire, so do not combine this with the Tauri hook for the same kind.

## 3. Persistence
- WebView2 stores permissions in the user data folder [C, MS docs "Manage user data folders"]. Tauri on Windows forces the data directory to `app_local_data_dir` (`manager/webview.rs:580-590`), i.e. `%LOCALAPPDATA%\ch.klacks-software.pennino.shell\EBWebView` [C code; the folder name is [I]]. Survives restarts.
- A decision set via `SetState` is saved in the profile by default (`SavesInProfile`, "persisted across sessions") [C, MS API docs via search]. wry never turns that off [C: it does not touch it].
- Tauri's own doc note: once the user decided persistently, the browser uses the saved preference and the handler is not called [C]. Consequences [I]: a "Block" the owner once clicked in a default prompt (before you added the handler) sticks and the handler never sees it; an Allow granted for an old server origin also stays. Recovery needs `ICoreWebView2Profile::ClearBrowsingData(Settings)` via `with_webview`, or deleting `EBWebView`. Plan a "reset microphone permission" action. The profile and origin are shared by bar and answer window.

## 4. macOS and Linux (later)
- **macOS:** wry implements `webView:requestMediaCapturePermissionForOrigin:...`; **with no handler it returns Grant silently, with handler `Default` it returns Prompt** [C, `wry_web_view_ui_delegate.rs:138-175`]. So always set the handler. The bundle needs `NSMicrophoneUsageDescription` in Info.plist (and the audio-input entitlement if hardened/sandboxed) [I, general macOS rule, not read in Tauri docs]. The OS TCC prompt appears once for the app.
- **Linux:** wry connects WebKitGTK `permission-request` and answers `UserMediaPermissionRequest` via the same handler (`webkitgtk/mod.rs:599-660`) [C]. Needs WebKitGTK built with media-stream/WebRTC and GStreamer (pipewire/pulse plugins); many distro builds ship without it, so `getUserMedia` may be missing [I, Tauri discussion #8426 mentions WebRTC on WebKitGTK; not read in depth].

## 5. Windows privacy switch
- Windows has "Let desktop apps access your microphone" (Settings > Privacy > Microphone). The registry value `HKCU\...\CapabilityAccessManager\ConsentStore\microphone` exists here and is `Allow`; per-app entries sit under `NonPackaged` [C, queried on this PC]. The capturing process is `msedgewebview2.exe`, not the shell exe [I].
- Which error the page sees when the switch is off is unverified: probably NotAllowedError or NotReadableError, or a stream with silence (a Firefox report shows the silent variant) [I]. Page plan: on error or an all-zero/`track.muted` stream, show "Windows blocks the microphone" with a button that signals the shell to open `ms-settings:privacy-microphone` (open it from Rust via the existing opener plugin; the bar has no IPC). Distill's `microphone-failure.helper.ts` plus `track.muted` already cover part of this.

## 6. Pitfalls
- **Focus:** `getUserMedia` itself needs no focus or user gesture on Chromium [I]. Capture while the bar is hidden or unfocused is untested; start recording only while visible. Hidden/occluded windows may be throttled [I].
- **Autoplay:** wry defaults `autoplay: true` and then passes `--autoplay-policy=no-user-gesture-required` [C], so `AudioContext.resume()` should not need a gesture.
- **AudioWorklet:** WebView2 is Chromium, so it works [I]. `addModule()` needs a same-origin script allowed by the page CSP. Staying on ScriptProcessorNode (deprecated but working) avoids this.
- **Sample rate:** a 16 kHz `AudioContext` is honored by Chromium [I]; Distill keeps the fallback and resample, keep it. Echo cancellation/voice isolation flags are wishes only.
- Every `new AudioContext`/stream must be closed (`track.stop()`), otherwise the Windows mic indicator stays on.
- Bar reload on fold (`reload()`) drops the stream; request the microphone per recording.

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! The two shell signals of `shell_signal`, carried out (`act`).
//! `reset` makes WebView2 forget the microphone decision stored for the server origin and then reloads the window, so the
//! next recording asks again and `permission::decide` grants it. Method: `ICoreWebView2Profile4::SetPermissionState` with
//! `COREWEBVIEW2_PERMISSION_KIND_MICROPHONE`, the server origin and `COREWEBVIEW2_PERMISSION_STATE_DEFAULT` (the WebView2 way
//! to clear a stored permission; it needs a WebView2 runtime 1.0.1988 or newer, which every current Windows has). The profile
//! is reached through the window's controller (`ICoreWebView2_13::Profile`). The call is asynchronous: the reload runs from its
//! completion handler, spawned on the async runtime, so the main thread never waits. If the runtime is too old (the cast
//! fails) or the call fails, the shell only reloads and says so in its log.
//! `open_privacy_settings` opens `ms-settings:privacy-microphone` (a constant, never a page value) with the system opener.

use crate::settings::SettingsStore;
use crate::shell_signal::ShellSignal;
use std::sync::Arc;
use tauri::{AppHandle, Manager, WebviewWindow};
use url::Url;

pub const WINDOWS_MIC_PRIVACY_URL: &str = "ms-settings:privacy-microphone";

/// Carries out a shell signal sent by the page of the window with the given label, on the async runtime (never inside the
/// navigation callback that received it).
pub fn act(app: &AppHandle, window_label: &'static str, signal: ShellSignal) {
    let app = app.clone();
    tauri::async_runtime::spawn(async move {
        match signal {
            ShellSignal::MicPrivacy => open_privacy_settings(),
            ShellSignal::MicReset => {
                if let Some(window) = app.get_webview_window(window_label) {
                    let server = app.state::<Arc<SettingsStore>>().server_url();
                    reset(&window, &server);
                }
            }
        }
    });
}

/// Opens the Windows privacy settings of the microphone.
pub fn open_privacy_settings() {
    if let Err(error) = tauri_plugin_opener::open_url(WINDOWS_MIC_PRIVACY_URL, None::<&str>) {
        eprintln!("could not open the Windows microphone settings: {error}");
    }
}

/// Clears the stored microphone decision of the server origin in the window's WebView2 profile, then reloads the window.
pub fn reset(window: &WebviewWindow, server: &Url) {
    let origin = server.origin().ascii_serialization();
    let reloading = window.clone();
    let result = window.with_webview(move |webview| {
        #[cfg(windows)]
        {
            let after = reloading.clone();
            if let Err(error) = clear_microphone(&webview.controller(), &origin, move || reload_later(after)) {
                eprintln!("could not reset the microphone permission: {error}");
                reload_later(reloading);
            }
        }
        #[cfg(not(windows))]
        {
            let _ = (webview, origin);
            reload_later(reloading);
        }
    });
    if let Err(error) = result {
        eprintln!("could not reach the webview for the microphone reset: {error}");
    }
}

fn reload_later(window: WebviewWindow) {
    tauri::async_runtime::spawn(async move {
        if let Err(error) = window.reload() {
            eprintln!("could not reload after the microphone reset: {error}");
        }
    });
}

#[cfg(windows)]
fn clear_microphone<F>(
    controller: &webview2_com::Microsoft::Web::WebView2::Win32::ICoreWebView2Controller,
    origin: &str,
    then: F,
) -> windows_core::Result<()>
where
    F: FnOnce() + 'static,
{
    use webview2_com::Microsoft::Web::WebView2::Win32::{
        ICoreWebView2Profile4, ICoreWebView2_13, COREWEBVIEW2_PERMISSION_KIND_MICROPHONE,
        COREWEBVIEW2_PERMISSION_STATE_DEFAULT,
    };
    use webview2_com::SetPermissionStateCompletedHandler;
    use windows_core::{Interface, HSTRING};

    unsafe {
        let core: ICoreWebView2_13 = controller.CoreWebView2()?.cast()?;
        let profile: ICoreWebView2Profile4 = core.Profile()?.cast()?;
        let handler = SetPermissionStateCompletedHandler::create(Box::new(move |result| {
            if let Err(error) = result {
                eprintln!("WebView2 did not reset the microphone permission: {error}");
            } else {
                println!("microphone permission reset");
            }
            then();
            Ok(())
        }));
        profile.SetPermissionState(
            COREWEBVIEW2_PERMISSION_KIND_MICROPHONE,
            &HSTRING::from(origin),
            COREWEBVIEW2_PERMISSION_STATE_DEFAULT,
            &handler,
        )
    }
}

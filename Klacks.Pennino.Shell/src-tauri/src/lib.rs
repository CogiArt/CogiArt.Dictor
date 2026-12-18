// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! Pennino desktop shell: a floating circle (local page, four commands), an input bar, the chat panel docked to the bar and a
//! text window (all orders, settings, sign-in), all three loading the server URL without any Tauri commands (the pages ask the
//! shell by reserved navigations). The bar and the text window grant the microphone and nothing else (`permission`), carry the shell marker and understand the
//! shell signals for the microphone (`shell_signal`, `mic_permission`). Start argument `--open` shows the text window right away.

mod bar_signal;
mod bar_window;
mod circle;
mod mic_permission;
mod native_drag;
mod panel_signal;
mod panel_window;
mod permission;
mod placement;
mod quit;
mod reachability;
mod server_url;
mod service_identity;
mod settings;
mod shell_signal;
mod text_window;
mod tray;
mod window_geometry;

use settings::SettingsStore;
use std::sync::Arc;
use tauri::{Manager, RunEvent};

const OPEN_ARGUMENT: &str = "--open";

/// Builds and runs the shell until "Beenden" in the tray or the × badge of the circle (`quit`).
pub fn run() {
    let app = tauri::Builder::default()
        .invoke_handler(tauri::generate_handler![
            circle::circle_open_bar,
            circle::circle_start_drag,
            circle::circle_open_settings,
            circle::circle_quit
        ])
        .setup(|app| {
            let store = Arc::new(SettingsStore::load(app.path().app_config_dir()?));
            app.manage(Arc::clone(&store));
            app.manage(bar_window::BarState::default());
            if let Some(circle_window) = app.get_webview_window(circle::CIRCLE_LABEL) {
                circle::init(&circle_window, store)?;
            }
            tray::create(app.handle())?;
            bar_window::prepare(app.handle());
            panel_window::prepare(app.handle());
            if std::env::args().any(|argument| argument == OPEN_ARGUMENT) {
                text_window::open(app.handle(), None)?;
            }
            Ok(())
        })
        .build(tauri::generate_context!())
        .expect("failed to build the Pennino shell");
    app.run(|_app, event| {
        if let RunEvent::ExitRequested { code: None, api, .. } = event {
            api.prevent_exit();
        }
    });
}

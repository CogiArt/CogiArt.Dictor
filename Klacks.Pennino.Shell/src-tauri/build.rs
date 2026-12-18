// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! Build script: generates the Tauri context and declares the app commands in the ACL manifest, so that a command is
//! callable only from a window whose capability grants it (the circle window), never by default.

const APP_COMMANDS: &[&str] = &["circle_open_bar", "circle_start_drag", "circle_open_settings", "circle_quit"];

fn main() {
    tauri_build::try_build(
        tauri_build::Attributes::new()
            .app_manifest(tauri_build::AppManifest::new().commands(APP_COMMANDS)),
    )
    .expect("failed to run the Tauri build script");
}

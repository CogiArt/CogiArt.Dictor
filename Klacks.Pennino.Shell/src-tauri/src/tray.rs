// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! Tray icon with the menu "Fenster öffnen", "Einstellungen", "Beenden". Only this menu quits the shell.

use crate::server_url::settings_url;
use crate::settings::SettingsStore;
use crate::text_window;
use std::sync::Arc;
use tauri::menu::{Menu, MenuEvent, MenuItem, PredefinedMenuItem};
use tauri::tray::TrayIconBuilder;
use tauri::{AppHandle, Manager};

const TRAY_ID: &str = "pennino";
const TRAY_TOOLTIP: &str = "Pennino";
const MENU_OPEN: &str = "open";
const MENU_SETTINGS: &str = "settings";
const MENU_QUIT: &str = "quit";
const LABEL_OPEN: &str = "Fenster öffnen";
const LABEL_SETTINGS: &str = "Einstellungen";
const LABEL_QUIT: &str = "Beenden";
const EXIT_CODE_OK: i32 = 0;

/// Builds the tray icon and its menu.
pub fn create(app: &AppHandle) -> tauri::Result<()> {
    let open = MenuItem::with_id(app, MENU_OPEN, LABEL_OPEN, true, None::<&str>)?;
    let settings = MenuItem::with_id(app, MENU_SETTINGS, LABEL_SETTINGS, true, None::<&str>)?;
    let separator = PredefinedMenuItem::separator(app)?;
    let quit = MenuItem::with_id(app, MENU_QUIT, LABEL_QUIT, true, None::<&str>)?;
    let menu = Menu::with_items(app, &[&open, &settings, &separator, &quit])?;
    let mut builder = TrayIconBuilder::with_id(TRAY_ID).tooltip(TRAY_TOOLTIP).menu(&menu).on_menu_event(on_menu_event);
    if let Some(icon) = app.default_window_icon() {
        builder = builder.icon(icon.clone());
    }
    builder.build(app)?;
    Ok(())
}

fn on_menu_event(app: &AppHandle, event: MenuEvent) {
    let result = match event.id().as_ref() {
        MENU_OPEN => text_window::open(app, None),
        MENU_SETTINGS => {
            let target = settings_url(&app.state::<Arc<SettingsStore>>().server_url());
            text_window::open(app, Some(target))
        }
        MENU_QUIT => {
            app.exit(EXIT_CODE_OK);
            Ok(())
        }
        _ => Ok(()),
    };
    if let Err(error) = result {
        eprintln!("tray action failed: {error}");
    }
}

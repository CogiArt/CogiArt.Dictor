// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! The floating circle window: forces its size (Windows widens small windows at creation), restores its saved
//! position (or a corner of the primary work area), saves every move, and offers the only three app commands, which
//! accept calls from the local circle page alone.

use crate::bar_window;
use crate::placement::{clamp_into, default_corner};
use crate::settings::{SavedPosition, SettingsStore};
use crate::text_window::{self, work_area};
use std::sync::Arc;
use tauri::{AppHandle, LogicalSize, PhysicalPosition, Webview, WebviewWindow, Window, WindowEvent};

pub const CIRCLE_LABEL: &str = "circle";
const CIRCLE_SIZE_LOGICAL: f64 = 64.0;
const CORNER_MARGIN_LOGICAL: f64 = 24.0;
const LOCAL_HOST_WINDOWS: &str = "tauri.localhost";
const LOCAL_SCHEME: &str = "tauri";
const LOCAL_HOST: &str = "localhost";
const NOT_ALLOWED: &str = "command not allowed for this webview";

/// Positions the circle, starts saving its moves and shows it.
pub fn init(circle: &WebviewWindow, store: Arc<SettingsStore>) -> tauri::Result<()> {
    circle.set_size(LogicalSize::new(CIRCLE_SIZE_LOGICAL, CIRCLE_SIZE_LOGICAL))?;
    let monitors = circle.available_monitors()?;
    let size = circle.outer_size()?;
    let (width, height) = (size.width as i32, size.height as i32);
    let saved = store.circle_position().and_then(|saved| {
        monitors
            .iter()
            .map(work_area)
            .find(|area| area.contains_centre_of(saved.x, saved.y, width, height))
            .map(|area| clamp_into(saved.x, saved.y, width, height, area))
    });
    let position = match saved {
        Some(position) => Some(position),
        None => circle.primary_monitor()?.or_else(|| monitors.first().cloned()).map(|monitor| {
            let margin = (CORNER_MARGIN_LOGICAL * monitor.scale_factor()).round() as i32;
            default_corner(width, work_area(&monitor), margin)
        }),
    };
    if let Some((x, y)) = position {
        circle.set_position(PhysicalPosition::new(x, y))?;
    }
    circle.on_window_event(move |event| match event {
        WindowEvent::Moved(position) => {
            store.remember_circle_position(SavedPosition { x: position.x, y: position.y });
        }
        WindowEvent::CloseRequested { api, .. } => api.prevent_close(),
        _ => {}
    });
    circle.show()
}

fn ensure_local_circle(webview: &Webview) -> Result<(), String> {
    let url = webview.url().map_err(|error| error.to_string())?;
    let host = url.host_str().unwrap_or_default();
    let local = host == LOCAL_HOST_WINDOWS || (url.scheme() == LOCAL_SCHEME && host == LOCAL_HOST);
    if webview.label() == CIRCLE_LABEL && local {
        Ok(())
    } else {
        Err(NOT_ALLOWED.to_string())
    }
}

/// Shows or hides the text window (click on the circle).
#[tauri::command]
pub async fn circle_toggle(app: AppHandle, webview: Webview) -> Result<(), String> {
    ensure_local_circle(&webview)?;
    text_window::toggle(&app).map_err(|error| error.to_string())
}

/// Turns the circle into the input bar (double click on the circle).
#[tauri::command]
pub async fn circle_open_bar(app: AppHandle, webview: Webview) -> Result<(), String> {
    ensure_local_circle(&webview)?;
    bar_window::open(&app).map_err(|error| error.to_string())
}

/// Starts a native drag of the circle window (mouse moved with the button held).
#[tauri::command]
pub fn circle_start_drag(window: Window, webview: Webview) -> Result<(), String> {
    ensure_local_circle(&webview)?;
    window.start_dragging().map_err(|error| error.to_string())
}

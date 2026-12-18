// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! The floating circle window: forces its size (Windows widens small windows at creation), restores its saved
//! position (or a corner of the primary work area), saves every move, and offers the only four app commands (open the
//! input bar, start a window drag, open the settings from the gear badge, quit Pennino from the × badge), which accept calls
//! from the local circle page alone. The shell tells the page its
//! state (idle, opening, server unreachable) by evaluating a fixed script in it; the page shows it as a style and tooltip.

use crate::bar_window;
use crate::native_drag;
use crate::placement::{default_corner, physical, restore_saved, ScaledArea};
use crate::quit;
use crate::settings::{SavedPosition, SettingsStore};
use crate::text_window;
use crate::window_geometry::{scaled_work_area, work_area};
use std::sync::Arc;
use tauri::{AppHandle, LogicalSize, Manager, PhysicalPosition, Webview, WebviewWindow, WindowEvent};

pub const CIRCLE_LABEL: &str = "circle";
const CIRCLE_SIZE_LOGICAL: f64 = 64.0;
const CORNER_MARGIN_LOGICAL: f64 = 24.0;
const LOCAL_HOST_WINDOWS: &str = "tauri.localhost";
const LOCAL_SCHEME: &str = "tauri";
const LOCAL_HOST: &str = "localhost";
const NOT_ALLOWED: &str = "command not allowed for this webview";

/// What the circle shows: nothing special, the bar is being opened, or the server could not be reached.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum CircleState {
    Idle,
    Opening,
    Unreachable,
}

impl CircleState {
    /// The state name the circle page knows (`circle.ts`, `CircleState`).
    pub fn page_name(self) -> &'static str {
        match self {
            Self::Idle => "idle",
            Self::Opening => "opening",
            Self::Unreachable => "unreachable",
        }
    }
}

/// Shows a state on the circle (the page function `penninoCircle.setState`, a fixed script with a fixed state name).
pub fn set_state(app: &AppHandle, state: CircleState) {
    if let Some(circle) = app.get_webview_window(CIRCLE_LABEL) {
        let script = format!("window.penninoCircle && window.penninoCircle.setState('{}')", state.page_name());
        if let Err(error) = circle.eval(script) {
            eprintln!("could not set the circle state: {error}");
        }
    }
}

/// Positions the circle, starts saving its moves and shows it.
pub fn init(circle: &WebviewWindow, store: Arc<SettingsStore>) -> tauri::Result<()> {
    circle.set_size(LogicalSize::new(CIRCLE_SIZE_LOGICAL, CIRCLE_SIZE_LOGICAL))?;
    let monitors = circle.available_monitors()?;
    let areas: Vec<ScaledArea> = monitors.iter().map(scaled_work_area).collect();
    let saved = store.circle_position().and_then(|saved| {
        restore_saved(saved.x, saved.y, saved.scale, CIRCLE_SIZE_LOGICAL, CIRCLE_SIZE_LOGICAL, &areas)
    });
    let position = match saved {
        Some(position) => Some(position),
        None => circle.primary_monitor()?.or_else(|| monitors.first().cloned()).map(|monitor| {
            let scale = monitor.scale_factor();
            default_corner(physical(CIRCLE_SIZE_LOGICAL, scale), work_area(&monitor), physical(CORNER_MARGIN_LOGICAL, scale))
        }),
    };
    if let Some((x, y)) = position {
        circle.set_position(PhysicalPosition::new(x, y))?;
    }
    let moved = circle.clone();
    circle.on_window_event(move |event| match event {
        WindowEvent::Moved(position) => {
            let (window, store, position) = (moved.clone(), Arc::clone(&store), *position);
            tauri::async_runtime::spawn(async move {
                let scale = window.scale_factor().ok();
                store.remember_circle_position(SavedPosition { x: position.x, y: position.y, scale });
            });
        }
        WindowEvent::ScaleFactorChanged { scale_factor, .. } => {
            let (window, store, scale) = (moved.clone(), Arc::clone(&store), *scale_factor);
            tauri::async_runtime::spawn(async move {
                if let Ok(position) = window.outer_position() {
                    store.correct_circle_scale(position.x, position.y, scale);
                }
            });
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

/// Turns the circle into the input bar (one click on the circle).
#[tauri::command]
pub async fn circle_open_bar(app: AppHandle, webview: Webview) -> Result<(), String> {
    ensure_local_circle(&webview)?;
    bar_window::open(&app).map_err(|error| error.to_string())
}

/// Starts the system move loop of the circle window (mouse moved with the button held); a sync command, so it runs on the
/// main thread. Does nothing when the button is already up.
#[tauri::command]
pub fn circle_start_drag(app: AppHandle, webview: Webview) -> Result<(), String> {
    ensure_local_circle(&webview)?;
    if let Some(handle) = app.get_webview_window(CIRCLE_LABEL).as_ref().and_then(native_drag::handle_of) {
        native_drag::start(handle);
    }
    Ok(())
}

/// Opens the settings in the text window, like the tray menu "Einstellungen" (the gear badge shown while the mouse is over
/// the circle).
#[tauri::command]
pub async fn circle_open_settings(app: AppHandle, webview: Webview) -> Result<(), String> {
    ensure_local_circle(&webview)?;
    text_window::open_settings(&app).map_err(|error| error.to_string())
}

/// Quits Pennino as a whole, like the tray menu "Beenden" (the × badge shown while the mouse is over the circle).
#[tauri::command]
pub async fn circle_quit(app: AppHandle, webview: Webview) -> Result<(), String> {
    ensure_local_circle(&webview)?;
    quit::request(&app);
    Ok(())
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! The text window: a normal window with the Windows frame and title bar, movable and resizable, independent of circle, bar and
//! chat panel (it never moves or resizes with them). It shows the server pages that the tray menu ("Alle Aufträge",
//! "Einstellungen"), the circle's gear, the bar (sign-in, gear command) and a draft card of the chat panel open. The first time
//! it opens centred on the monitor of the bar (else the circle); afterwards it comes back at the place and size the owner last
//! gave it (`SettingsStore`, also across restarts, moved fully onto a connected monitor and shrunk to it when needed). It
//! loads the configured server URL as remote content with no Tauri commands, stays on the server's origin (other web links go
//! to the default browser) and hides instead of closing. It grants the microphone (dictation) and nothing else, defines the
//! shell marker before any page script and understands the shell signals (`shell_signal`): reset the microphone permission,
//! open the Windows microphone settings.
//! The native drag-and-drop handler is off, so files dropped onto the page reach it as HTML drop events (attachments); a
//! drop the page does not take would navigate to `file://`, which is blocked (never opened, not even in the browser).

use crate::bar_window::BAR_LABEL;
use crate::circle::CIRCLE_LABEL;
use crate::mic_permission;
use crate::permission;
use crate::placement::{centred_in, physical, restore_bounds, Fitted, ScaledArea};
use crate::server_url::{is_allowed_navigation, is_external_web_link, settings_url};
use crate::settings::{SavedBounds, SettingsStore};
use crate::shell_signal::{self, SHELL_MARKER_SCRIPT};
use crate::window_geometry::scaled_work_area;
use std::sync::Arc;
use tauri::webview::{NewWindowResponse, PageLoadEvent};
use tauri::{AppHandle, Manager, Monitor, PhysicalPosition, PhysicalSize, WebviewUrl, WebviewWindow, WebviewWindowBuilder, WindowEvent};
use url::Url;

pub const TEXT_LABEL: &str = "text";
const TEXT_TITLE: &str = "Pennino";
const TEXT_WIDTH: f64 = 420.0;
const TEXT_HEIGHT: f64 = 640.0;
const TEXT_MIN_WIDTH: f64 = 320.0;
const TEXT_MIN_HEIGHT: f64 = 400.0;
const LOGIN_PATH: &str = "login";
const ORDERS_PATH: &str = "orders/";

/// Shows the text window where it is (or, when it is created, where the owner last had it) with the keyboard focus and, when
/// given, loads the target (which must be on the server's origin).
pub fn open(app: &AppHandle, target: Option<Url>) -> tauri::Result<()> {
    let window = load(app, target)?;
    if window.is_minimized()? {
        window.unminimize()?;
    }
    window.show()?;
    window.set_focus()
}

/// Shows the text window on the server's settings page (tray menu "Einstellungen", the circle's gear badge and the bar's gear
/// command).
pub fn open_settings(app: &AppHandle) -> tauri::Result<()> {
    open(app, Some(settings_url(&server(app))))
}

/// The full draft page of one order: `/orders/<id>` on the server (opened from a draft card in the chat panel).
pub fn order_page_url(server: &Url, order_id: &str) -> Url {
    server.join(&format!("{ORDERS_PATH}{order_id}")).unwrap_or_else(|_| server.clone())
}

/// The sign-in page on the server.
pub fn login_url(server: &Url) -> Url {
    server.join(LOGIN_PATH).unwrap_or_else(|_| server.clone())
}

fn server(app: &AppHandle) -> Url {
    app.state::<Arc<SettingsStore>>().server_url()
}

fn load(app: &AppHandle, target: Option<Url>) -> tauri::Result<WebviewWindow> {
    match (app.get_webview_window(TEXT_LABEL), target) {
        (Some(window), Some(target)) => {
            window.navigate(target)?;
            Ok(window)
        }
        (Some(window), None) => Ok(window),
        (None, Some(target)) => create(app, target),
        (None, None) => create(app, server(app)),
    }
}

fn create(app: &AppHandle, initial: Url) -> tauri::Result<WebviewWindow> {
    let navigation_server = server(app);
    let signalling = app.clone();
    let window = WebviewWindowBuilder::new(app, TEXT_LABEL, WebviewUrl::External(initial))
        .title(TEXT_TITLE)
        .inner_size(TEXT_WIDTH, TEXT_HEIGHT)
        .min_inner_size(TEXT_MIN_WIDTH, TEXT_MIN_HEIGHT)
        .resizable(true)
        .always_on_top(false)
        .visible(false)
        .disable_drag_drop_handler()
        .initialization_script(SHELL_MARKER_SCRIPT)
        .on_permission_request(|_webview, kind| permission::decide(kind))
        .on_navigation(move |target| {
            if let Some(signal) = shell_signal::classify(&navigation_server, target) {
                mic_permission::act(&signalling, TEXT_LABEL, signal);
                return false;
            }
            if is_allowed_navigation(&navigation_server, target) {
                return true;
            }
            open_in_browser(target);
            false
        })
        .on_new_window(|target, _features| {
            open_in_browser(&target);
            NewWindowResponse::Deny
        })
        .on_page_load(|_window, payload| {
            if payload.event() == PageLoadEvent::Finished {
                println!("text window loaded {}", payload.url());
            }
        })
        .build()?;
    let (events, handle) = (window.clone(), app.clone());
    window.on_window_event(move |event| match event {
        WindowEvent::CloseRequested { api, .. } => {
            api.prevent_close();
            let _ = events.hide();
        }
        WindowEvent::Moved(_) | WindowEvent::Resized(_) | WindowEvent::ScaleFactorChanged { .. } => {
            let (app, window) = (handle.clone(), events.clone());
            tauri::async_runtime::spawn(async move { remember_bounds(&app, &window) });
        }
        _ => {}
    });
    if let Err(error) = place_initially(app, &window) {
        eprintln!("the text window could not be placed: {error}");
    }
    Ok(window)
}

fn open_in_browser(target: &Url) {
    if !is_external_web_link(target) {
        println!("blocked navigation to {}", target.scheme());
        return;
    }
    if let Err(error) = tauri_plugin_opener::open_url(target.as_str(), None::<&str>) {
        eprintln!("could not open the browser: {error}");
    }
}

/// Puts the new (still hidden) window where the owner last had it, else centred on the monitor of the bar or the circle,
/// with the last size (else the default size).
fn place_initially(app: &AppHandle, window: &WebviewWindow) -> tauri::Result<()> {
    let (frame_width, frame_height) = logical_frame(window)?;
    let saved = app.state::<Arc<SettingsStore>>().text_window_bounds();
    let areas: Vec<ScaledArea> = window.available_monitors()?.iter().map(scaled_work_area).collect();
    let restored = saved.and_then(|bounds| {
        restore_bounds(bounds.x, bounds.y, bounds.scale, bounds.width + frame_width, bounds.height + frame_height, &areas)
    });
    let fitted = match restored {
        Some(fitted) => Some(fitted),
        None => home_monitor(app, window)?.map(|monitor| {
            let (width, height) = saved.map_or((TEXT_WIDTH, TEXT_HEIGHT), |bounds| (bounds.width, bounds.height));
            centred_in(width + frame_width, height + frame_height, scaled_work_area(&monitor))
        }),
    };
    match fitted {
        Some(fitted) => apply(window, fitted, frame_width, frame_height),
        None => Ok(()),
    }
}

/// The monitor the owner works on: the one of the visible bar, else the circle's, else the primary one.
fn home_monitor(app: &AppHandle, window: &WebviewWindow) -> tauri::Result<Option<Monitor>> {
    let visible_bar = app.get_webview_window(BAR_LABEL).filter(|bar| bar.is_visible().unwrap_or(false));
    for anchor in [visible_bar, app.get_webview_window(CIRCLE_LABEL)].into_iter().flatten() {
        if let Some(monitor) = anchor.current_monitor()? {
            return Ok(Some(monitor));
        }
    }
    window.primary_monitor()
}

/// Moves the window to the fitted place first (Windows may rescale it on a monitor with another scale), then gives it the
/// fitted size without its frame.
fn apply(window: &WebviewWindow, fitted: Fitted, frame_width: f64, frame_height: f64) -> tauri::Result<()> {
    window.set_position(PhysicalPosition::new(fitted.rect.x, fitted.rect.y))?;
    let width = (fitted.rect.width - physical(frame_width, fitted.scale)).max(0) as u32;
    let height = (fitted.rect.height - physical(frame_height, fitted.scale)).max(0) as u32;
    window.set_size(PhysicalSize::new(width, height))
}

/// The width and height the frame (borders, title bar) adds to the inner size, in logical pixels.
fn logical_frame(window: &WebviewWindow) -> tauri::Result<(f64, f64)> {
    let scale = window.scale_factor()?;
    let outer = window.outer_size()?;
    let inner = window.inner_size()?;
    Ok((
        f64::from(outer.width.saturating_sub(inner.width)) / scale,
        f64::from(outer.height.saturating_sub(inner.height)) / scale,
    ))
}

/// Remembers the place and size of the visible window in its normal state (a minimized or maximized window keeps the last
/// normal place and size).
fn remember_bounds(app: &AppHandle, window: &WebviewWindow) {
    let normal = window.is_visible().unwrap_or(false)
        && !window.is_minimized().unwrap_or(true)
        && !window.is_maximized().unwrap_or(true);
    if !normal {
        return;
    }
    let (Ok(position), Ok(inner), Ok(scale)) = (window.outer_position(), window.inner_size(), window.scale_factor()) else {
        return;
    };
    let bounds = SavedBounds {
        x: position.x,
        y: position.y,
        width: f64::from(inner.width) / scale,
        height: f64::from(inner.height) / scale,
        scale,
    };
    app.state::<Arc<SettingsStore>>().remember_text_window_bounds(bounds);
}

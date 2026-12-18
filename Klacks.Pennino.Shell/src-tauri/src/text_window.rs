// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! The text window: loads the configured server URL as remote content with no Tauri commands, stays on the server's
//! origin (other web links go to the default browser), opens beside the circle (or above the input bar) and hides instead
//! of closing. It grants the microphone (dictation) and nothing else, defines the shell marker before any page script and
//! understands the shell signals (`shell_signal`): reset the microphone permission, open the Windows microphone settings.
//! The native drag-and-drop handler is off, so files dropped onto the page reach it as HTML drop events (attachments); a
//! drop the page does not take would navigate to `file://`, which is blocked (never opened, not even in the browser).

use crate::circle::CIRCLE_LABEL;
use crate::mic_permission;
use crate::permission;
use crate::shell_signal::{self, SHELL_MARKER_SCRIPT};
use crate::placement::{above_or_below, beside, physical, rescale, Rect, ScaledArea};
use crate::server_url::{is_allowed_navigation, is_external_web_link, settings_url};
use crate::settings::SettingsStore;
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
const GAP_LOGICAL: f64 = 8.0;
const WINDOW_PATH: &str = "/w";
const ORDER_QUERY_PARAMETER: &str = "order";
const LOGIN_PATH: &str = "login";

/// Shows the text window and, when given, loads the target (which must be on the server's origin).
pub fn open(app: &AppHandle, target: Option<Url>) -> tauri::Result<()> {
    let window = load(app, target)?;
    show_beside_circle(app, &window)
}

/// Shows the text window on the server's settings page (tray menu "Einstellungen" and the circle's gear badge).
pub fn open_settings(app: &AppHandle) -> tauri::Result<()> {
    open(app, Some(settings_url(&server(app))))
}

/// The answer page of one order: `/w?order=<id>` on the server.
pub fn order_url(server: &Url, order_id: &str) -> Url {
    let mut url = server.join(WINDOW_PATH).unwrap_or_else(|_| server.clone());
    url.query_pairs_mut().clear().append_pair(ORDER_QUERY_PARAMETER, order_id);
    url
}

/// The sign-in page on the server.
pub fn login_url(server: &Url) -> Url {
    server.join(LOGIN_PATH).unwrap_or_else(|_| server.clone())
}

/// Shows the answer window on the given order above (or below) the bar, without taking the focus from the bar. The page is
/// only reloaded when the window is missing or not on that order already (an open /w follows the order through the
/// BroadcastChannel 'pennino').
pub fn show_order_above(app: &AppHandle, bar: &WebviewWindow, order_id: &str) -> tauri::Result<()> {
    let target = order_url(&server(app), order_id);
    let window = match app.get_webview_window(TEXT_LABEL) {
        Some(window) => {
            if window.url().ok().as_ref() != Some(&target) {
                window.navigate(target)?;
            }
            window
        }
        None => create(app, target)?,
    };
    show_above(&window, bar, false)
}

/// Shows the answer window above (or below) the bar; when a target is given it is loaded first. `focus` moves the keyboard
/// focus into the answer window (the sign-in page needs it).
pub fn show_target_above(app: &AppHandle, bar: &WebviewWindow, target: Option<Url>, focus: bool) -> tauri::Result<()> {
    let window = load(app, target)?;
    show_above(&window, bar, focus)
}

/// Shows the answer window above the bar when it is hidden or missing (on its last page, or on the server start page, which
/// opens the newest open order), hides it when it is visible. Returns whether it is visible afterwards.
pub fn toggle_above(app: &AppHandle, bar: &WebviewWindow) -> tauri::Result<bool> {
    if is_visible(app) {
        hide(app)?;
        return Ok(false);
    }
    show_target_above(app, bar, None, false)?;
    Ok(true)
}

/// Moves a visible answer window along with the bar (the owner dragged the bar), keeping its size.
pub fn follow_bar(app: &AppHandle, bar_window: &WebviewWindow) -> tauri::Result<()> {
    let Some(window) = app.get_webview_window(TEXT_LABEL) else { return Ok(()) };
    if !window.is_visible()? {
        return Ok(());
    }
    if let Some(monitor) = bar_window.current_monitor()? {
        let scale = monitor.scale_factor();
        let bar = window_rect(bar_window)?;
        let (width, height, _) = outer_size_at(&window, scale)?;
        let placement = above_or_below(bar, width, height, height, work_area(&monitor), physical(GAP_LOGICAL, scale));
        window.set_position(PhysicalPosition::new(placement.x, placement.y))?;
    }
    Ok(())
}

/// Hides the answer window when it exists.
pub fn hide(app: &AppHandle) -> tauri::Result<()> {
    match app.get_webview_window(TEXT_LABEL) {
        Some(window) => window.hide(),
        None => Ok(()),
    }
}

/// True when the answer window exists and is visible.
pub fn is_visible(app: &AppHandle) -> bool {
    app.get_webview_window(TEXT_LABEL).and_then(|window| window.is_visible().ok()).unwrap_or(false)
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
    let hidden = window.clone();
    window.on_window_event(move |event| {
        if let WindowEvent::CloseRequested { api, .. } = event {
            api.prevent_close();
            let _ = hidden.hide();
        }
    });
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

fn show_beside_circle(app: &AppHandle, window: &WebviewWindow) -> tauri::Result<()> {
    if let Some(circle) = app.get_webview_window(CIRCLE_LABEL) {
        if let Some(monitor) = circle.current_monitor()? {
            let scale = monitor.scale_factor();
            let anchor = window_rect(&circle)?;
            let (width, height, _) = outer_size_at(window, scale)?;
            let (x, y) = beside(anchor, width, height, work_area(&monitor), physical(GAP_LOGICAL, scale));
            window.set_position(PhysicalPosition::new(x, y))?;
        }
    }
    window.show()?;
    window.set_focus()
}

fn show_above(window: &WebviewWindow, bar_window: &WebviewWindow, focus: bool) -> tauri::Result<()> {
    if let Some(monitor) = bar_window.current_monitor()? {
        let bar = window_rect(bar_window)?;
        let scale = monitor.scale_factor();
        let (width, _, frame_height) = outer_size_at(window, scale)?;
        let height = physical(TEXT_HEIGHT, scale) + frame_height;
        let min_height = physical(TEXT_MIN_HEIGHT, scale) + frame_height;
        let placement = above_or_below(bar, width, height, min_height, work_area(&monitor), physical(GAP_LOGICAL, scale));
        window.set_position(PhysicalPosition::new(placement.x, placement.y))?;
        let inner_width = window.inner_size()?.width;
        let inner_height = (placement.height - frame_height).max(0) as u32;
        window.set_size(PhysicalSize::new(inner_width, inner_height))?;
    }
    window.show()?;
    if focus {
        window.set_focus()?;
    }
    Ok(())
}

/// The outer rectangle of a window in physical pixels.
pub fn window_rect(window: &WebviewWindow) -> tauri::Result<Rect> {
    let position = window.outer_position()?;
    let size = window.outer_size()?;
    Ok(Rect { x: position.x, y: position.y, width: size.width as i32, height: size.height as i32 })
}

/// The work area of a monitor with its scale factor.
pub fn scaled_work_area(monitor: &Monitor) -> ScaledArea {
    ScaledArea { area: work_area(monitor), scale: monitor.scale_factor() }
}

/// The outer size a window will have on a monitor with the given scale (Windows keeps the logical size when a window moves
/// to a monitor with another scale), and its frame height there.
fn outer_size_at(window: &WebviewWindow, scale: f64) -> tauri::Result<(i32, i32, i32)> {
    let current = window.scale_factor()?;
    let outer = window.outer_size()?;
    let inner = window.inner_size()?;
    let width = rescale(outer.width as i32, current, scale);
    let height = rescale(outer.height as i32, current, scale);
    let frame_height = rescale(outer.height.saturating_sub(inner.height) as i32, current, scale);
    Ok((width, height, frame_height))
}

/// The work area of a monitor (screen without the taskbar) in physical pixels.
pub fn work_area(monitor: &Monitor) -> Rect {
    let work = monitor.work_area();
    Rect { x: work.position.x, y: work.position.y, width: work.size.width as i32, height: work.size.height as i32 }
}

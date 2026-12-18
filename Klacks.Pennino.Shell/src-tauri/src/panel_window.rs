// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! The chat panel: a frameless, transparent, non-resizable, always-on-top window docked to the input bar, as wide as the bar,
//! directly above it when the bar sits in the lower half of its monitor's work area and directly below it in the upper half
//! (`placement::docked`). It loads the server route `/panel` as remote content with no Tauri commands and shows the
//! conversation the bar writes; the input stays in the bar. The speech-bubbles command of the bar toggles it, every sent turn
//! shows it, and it moves with the bar (drag, monitor or scale change). Its page talks back only by navigating to reserved
//! paths (`panel_signal`): hide the panel (× or Escape there) and open an order's full draft page in the text window. After
//! every show or hide the keyboard focus goes back to the bar, so the owner keeps typing there.
//! The page asks for no permission (it has no microphone); every request is denied. Like the other remote windows it defines
//! the shell marker before any page script, so the page knows it runs in the shell. It is created hidden next to the bar at
//! start, so its page listens on the channel 'pennino' before the first order is sent; folding the bar loads it again, so a
//! fresh bar starts with an empty conversation; an open that finds the bar page not ready (server was down) loads the panel again too.
//! Closing the panel by the system (Alt+F4) only hides it; the bar then still shows its speech-bubbles command as "hide" until the
//! next toggle (the panel never takes the focus, so this is rare).

use crate::bar_window::BAR_LABEL;
use crate::panel_signal::{classify, PanelNavigation, PanelSignal, PANEL_PATH};
use crate::placement::{docked, physical};
use crate::settings::SettingsStore;
use crate::shell_signal::SHELL_MARKER_SCRIPT;
use crate::text_window::{self, order_page_url};
use crate::window_geometry::{window_rect, work_area};
use std::sync::Arc;
use tauri::webview::{NewWindowResponse, PermissionResponse};
use tauri::{AppHandle, Manager, PhysicalPosition, PhysicalSize, WebviewUrl, WebviewWindow, WebviewWindowBuilder, WindowEvent};
use url::Url;

pub const PANEL_LABEL: &str = "panel";
const PANEL_TITLE: &str = "Pennino";
const PANEL_WIDTH: f64 = 640.0;
const PANEL_HEIGHT: f64 = 480.0;
const PANEL_MIN_HEIGHT: f64 = 200.0;
const PANEL_GAP: i32 = 0;
const PANEL_ORDER_PARAMETER: &str = "order";

/// Creates the hidden panel at start, so its page already listens when the first order is sent.
pub fn prepare(app: &AppHandle) {
    if app.get_webview_window(PANEL_LABEL).is_none() {
        if let Err(error) = create(app, panel_url(&server(app), None)) {
            eprintln!("could not prepare the chat panel: {error}");
        }
    }
}

/// Shows the panel docked to the bar and gives the focus back to the bar. When the panel has to be created first, its page
/// starts on the given order (it missed the channel message of that order).
pub fn show_docked(app: &AppHandle, bar: &WebviewWindow, order_id: Option<&str>) -> tauri::Result<()> {
    let window = match app.get_webview_window(PANEL_LABEL) {
        Some(window) => window,
        None => create(app, panel_url(&server(app), order_id))?,
    };
    place(&window, bar)?;
    window.show()?;
    bar.set_focus()
}

/// Shows the panel when it is hidden, hides it when it is visible (the speech-bubbles command).
pub fn toggle(app: &AppHandle, bar: &WebviewWindow) -> tauri::Result<()> {
    if is_visible(app) {
        hide(app)?;
        return bar.set_focus();
    }
    show_docked(app, bar, None)
}

/// Moves a visible panel along with the bar (the owner dragged it, or its monitor or scale changed).
pub fn follow_bar(app: &AppHandle, bar: &WebviewWindow) -> tauri::Result<()> {
    let Some(window) = app.get_webview_window(PANEL_LABEL) else { return Ok(()) };
    if !window.is_visible()? {
        return Ok(());
    }
    place(&window, bar)
}

/// Hides the panel when it exists.
pub fn hide(app: &AppHandle) -> tauri::Result<()> {
    match app.get_webview_window(PANEL_LABEL) {
        Some(window) => window.hide(),
        None => Ok(()),
    }
}

/// Hides the panel and loads its page again, so the next conversation starts empty (the bar was folded).
pub fn reset(app: &AppHandle) -> tauri::Result<()> {
    match app.get_webview_window(PANEL_LABEL) {
        Some(window) => {
            window.hide()?;
            window.navigate(panel_url(&server(app), None))
        }
        None => Ok(()),
    }
}

/// True when the panel exists and is visible.
pub fn is_visible(app: &AppHandle) -> bool {
    app.get_webview_window(PANEL_LABEL).and_then(|window| window.is_visible().ok()).unwrap_or(false)
}

fn place(window: &WebviewWindow, bar_window: &WebviewWindow) -> tauri::Result<()> {
    let Some(monitor) = bar_window.current_monitor()? else { return Ok(()) };
    let scale = monitor.scale_factor();
    let bar = window_rect(bar_window)?;
    let placement = docked(
        bar,
        physical(PANEL_HEIGHT, scale),
        physical(PANEL_MIN_HEIGHT, scale),
        work_area(&monitor),
        PANEL_GAP,
    );
    window.set_position(PhysicalPosition::new(placement.x, placement.y))?;
    window.set_size(PhysicalSize::new(bar.width.max(0) as u32, placement.height.max(0) as u32))
}

fn server(app: &AppHandle) -> Url {
    app.state::<Arc<SettingsStore>>().server_url()
}

fn panel_url(server: &Url, order_id: Option<&str>) -> Url {
    let mut url = server.join(PANEL_PATH).unwrap_or_else(|_| server.clone());
    if let Some(id) = order_id {
        url.query_pairs_mut().append_pair(PANEL_ORDER_PARAMETER, id);
    }
    url
}

fn act(app: &AppHandle, signal: PanelSignal) -> tauri::Result<()> {
    match signal {
        PanelSignal::Close => {
            hide(app)?;
            match app.get_webview_window(BAR_LABEL) {
                Some(bar) if bar.is_visible().unwrap_or(false) => bar.set_focus(),
                _ => Ok(()),
            }
        }
        PanelSignal::Open(order_id) => text_window::open(app, Some(order_page_url(&server(app), &order_id))),
    }
}

fn create(app: &AppHandle, initial: Url) -> tauri::Result<WebviewWindow> {
    let navigation_server = server(app);
    let handle = app.clone();
    let window = WebviewWindowBuilder::new(app, PANEL_LABEL, WebviewUrl::External(initial))
        .title(PANEL_TITLE)
        .inner_size(PANEL_WIDTH, PANEL_HEIGHT)
        .resizable(false)
        .maximizable(false)
        .minimizable(false)
        .decorations(false)
        .transparent(true)
        .shadow(false)
        .always_on_top(true)
        .skip_taskbar(true)
        .focused(false)
        .visible(false)
        .disable_drag_drop_handler()
        .initialization_script(SHELL_MARKER_SCRIPT)
        .on_permission_request(|_webview, _kind| PermissionResponse::Deny)
        .on_navigation(move |target| match classify(&navigation_server, target) {
            PanelNavigation::Allow => true,
            PanelNavigation::Signal(signal) => {
                let app = handle.clone();
                tauri::async_runtime::spawn(async move {
                    if let Err(error) = act(&app, signal) {
                        eprintln!("chat panel action failed: {error}");
                    }
                });
                false
            }
            PanelNavigation::Deny => {
                println!("chat panel navigation blocked");
                false
            }
        })
        .on_new_window(|_target, _features| NewWindowResponse::Deny)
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

#[cfg(test)]
mod tests {
    use super::*;
    use crate::server_url::default_server_url;

    #[test]
    fn panel_url_is_the_panel_route_with_an_optional_order() {
        let server = default_server_url();
        assert_eq!(panel_url(&server, None).as_str(), "http://127.0.0.1:5090/panel");
        assert_eq!(
            panel_url(&server, Some("0b6e11aa-22bb-43cc-84dd-55ee66ff7788")).as_str(),
            "http://127.0.0.1:5090/panel?order=0b6e11aa-22bb-43cc-84dd-55ee66ff7788"
        );
    }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! The input bar: a frameless, transparent, always-on-top window that loads the server route `/bar` as remote content with
//! no Tauri commands. A double click on the circle hides the circle and shows the bar at the circle's place. The page talks
//! back only by navigating to reserved paths (`bar_signal`), which this window cancels and turns into actions: show the
//! answer window above the bar, open the sign-in page there, or fold bar and answer window back into the circle. Folding
//! reloads the bar page while it is hidden, so the next double click starts a fresh order. The actions run on the async
//! runtime, never inside the navigation callback: creating the answer window on the main thread there blocks the event loop.

use crate::bar_signal::{classify, BarNavigation, BarSignal, BAR_PATH};
use crate::circle::CIRCLE_LABEL;
use crate::placement::centred_on;
use crate::settings::SettingsStore;
use crate::text_window::{self, login_url, window_rect, work_area};
use std::sync::Arc;
use tauri::webview::NewWindowResponse;
use tauri::{AppHandle, Manager, PhysicalPosition, WebviewUrl, WebviewWindow, WebviewWindowBuilder, WindowEvent};
use url::Url;

pub const BAR_LABEL: &str = "bar";
const BAR_TITLE: &str = "Pennino";
const BAR_WIDTH: f64 = 640.0;
const BAR_HEIGHT: f64 = 72.0;

/// Hides the circle and shows the bar centred on the circle's place (kept on screen) with the keyboard focus. An open
/// answer window moves above the bar.
pub fn open(app: &AppHandle) -> tauri::Result<()> {
    let bar = match app.get_webview_window(BAR_LABEL) {
        Some(bar) => bar,
        None => create(app)?,
    };
    if let Some(circle) = app.get_webview_window(CIRCLE_LABEL) {
        if let Some(monitor) = circle.current_monitor()? {
            let own = bar.outer_size()?;
            let (x, y) = centred_on(window_rect(&circle)?, own.width as i32, own.height as i32, work_area(&monitor));
            bar.set_position(PhysicalPosition::new(x, y))?;
        }
        circle.hide()?;
    }
    bar.show()?;
    bar.set_focus()?;
    if text_window::is_visible(app) {
        text_window::show_target_above(app, &bar, None, false)?;
        bar.set_focus()?;
    }
    Ok(())
}

/// Hides bar and answer window, shows the circle again and reloads the hidden bar page for the next order.
pub fn fold(app: &AppHandle) -> tauri::Result<()> {
    text_window::hide(app)?;
    if let Some(bar) = app.get_webview_window(BAR_LABEL) {
        bar.hide()?;
        bar.navigate(bar_url(&server(app)))?;
    }
    if let Some(circle) = app.get_webview_window(CIRCLE_LABEL) {
        circle.show()?;
    }
    Ok(())
}

fn act(app: &AppHandle, signal: BarSignal) -> tauri::Result<()> {
    if matches!(signal, BarSignal::Close) {
        return fold(app);
    }
    let Some(bar) = app.get_webview_window(BAR_LABEL) else { return Ok(()) };
    if !bar.is_visible()? {
        println!("bar signal ignored, the bar is folded");
        return Ok(());
    }
    match signal {
        BarSignal::Sent(order_id) => {
            text_window::show_order_above(app, &bar, &order_id)?;
            bar.set_focus()
        }
        BarSignal::Login => text_window::show_target_above(app, &bar, Some(login_url(&server(app))), true),
        BarSignal::Close => Ok(()),
    }
}

fn server(app: &AppHandle) -> Url {
    app.state::<Arc<SettingsStore>>().server_url()
}

fn bar_url(server: &Url) -> Url {
    server.join(BAR_PATH).unwrap_or_else(|_| server.clone())
}

fn create(app: &AppHandle) -> tauri::Result<WebviewWindow> {
    let server = server(app);
    let navigation_server = server.clone();
    let handle = app.clone();
    let window = WebviewWindowBuilder::new(app, BAR_LABEL, WebviewUrl::External(bar_url(&server)))
        .title(BAR_TITLE)
        .inner_size(BAR_WIDTH, BAR_HEIGHT)
        .resizable(false)
        .maximizable(false)
        .minimizable(false)
        .decorations(false)
        .transparent(true)
        .shadow(false)
        .always_on_top(true)
        .skip_taskbar(true)
        .visible(false)
        .on_navigation(move |target| match classify(&navigation_server, target) {
            BarNavigation::Allow => true,
            BarNavigation::Signal(signal) => {
                let app = handle.clone();
                tauri::async_runtime::spawn(async move {
                    if let Err(error) = act(&app, signal) {
                        eprintln!("bar action failed: {error}");
                    }
                });
                false
            }
            BarNavigation::Deny => {
                println!("bar navigation blocked");
                false
            }
        })
        .on_new_window(|_target, _features| NewWindowResponse::Deny)
        .build()?;
    let folding = app.clone();
    window.on_window_event(move |event| {
        if let WindowEvent::CloseRequested { api, .. } = event {
            api.prevent_close();
            if let Err(error) = fold(&folding) {
                eprintln!("could not fold the bar: {error}");
            }
        }
    });
    Ok(window)
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! The text window: loads the configured server URL as remote content with no Tauri commands, stays on the server's
//! origin (other web links go to the default browser), opens beside the circle and hides instead of closing.

use crate::circle::CIRCLE_LABEL;
use crate::placement::{beside, Rect};
use crate::server_url::{is_allowed_navigation, is_external_web_link};
use crate::settings::SettingsStore;
use std::sync::Arc;
use tauri::webview::{NewWindowResponse, PageLoadEvent};
use tauri::{AppHandle, Manager, WebviewUrl, WebviewWindow, WebviewWindowBuilder, WindowEvent};
use url::Url;

pub const TEXT_LABEL: &str = "text";
const TEXT_TITLE: &str = "Pennino";
const TEXT_WIDTH: f64 = 420.0;
const TEXT_HEIGHT: f64 = 640.0;
const TEXT_MIN_WIDTH: f64 = 320.0;
const TEXT_MIN_HEIGHT: f64 = 400.0;
const GAP_LOGICAL: f64 = 8.0;

/// Shows the text window when it is hidden or missing, hides it when it is visible.
pub fn toggle(app: &AppHandle) -> tauri::Result<()> {
    match app.get_webview_window(TEXT_LABEL) {
        Some(window) if window.is_visible()? => window.hide(),
        Some(window) => show_beside_circle(app, &window),
        None => {
            let window = create(app)?;
            show_beside_circle(app, &window)
        }
    }
}

/// Shows the text window and, when given, loads the target (which must be on the server's origin).
pub fn open(app: &AppHandle, target: Option<Url>) -> tauri::Result<()> {
    let window = match app.get_webview_window(TEXT_LABEL) {
        Some(window) => window,
        None => create(app)?,
    };
    if let Some(target) = target {
        window.navigate(target)?;
    }
    show_beside_circle(app, &window)
}

fn create(app: &AppHandle) -> tauri::Result<WebviewWindow> {
    let server = app.state::<Arc<SettingsStore>>().server_url();
    let navigation_server = server.clone();
    let window = WebviewWindowBuilder::new(app, TEXT_LABEL, WebviewUrl::External(server))
        .title(TEXT_TITLE)
        .inner_size(TEXT_WIDTH, TEXT_HEIGHT)
        .min_inner_size(TEXT_MIN_WIDTH, TEXT_MIN_HEIGHT)
        .resizable(true)
        .always_on_top(true)
        .visible(false)
        .on_navigation(move |target| {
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
            let position = circle.outer_position()?;
            let size = circle.outer_size()?;
            let anchor = Rect { x: position.x, y: position.y, width: size.width as i32, height: size.height as i32 };
            let work = monitor.work_area();
            let area = Rect {
                x: work.position.x,
                y: work.position.y,
                width: work.size.width as i32,
                height: work.size.height as i32,
            };
            let own = window.outer_size()?;
            let (x, y) = beside(anchor, own.width as i32, own.height as i32, area, (GAP_LOGICAL * scale).round() as i32);
            window.set_position(tauri::PhysicalPosition::new(x, y))?;
        }
    }
    window.show()?;
    window.set_focus()
}

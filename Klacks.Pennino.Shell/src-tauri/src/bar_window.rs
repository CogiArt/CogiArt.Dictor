// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! The input bar: a frameless, transparent, always-on-top window that loads the server route `/bar?shell=1` as remote
//! content with no Tauri commands. One click on the circle opens it: the
//! shell first checks that the server answers, then shows the bar once its page has reported ready (`/bar/__ready`), at
//! the place the owner last dragged it to (else centred on the circle). If the server does not answer, or the page does not
//! report ready in time, the bar stays hidden (or folds) and the circle shows "server unreachable"; so the owner never
//! faces a browser error page without a way out. The page talks back only by navigating to reserved paths (`bar_signal`),
//! which this window cancels and turns into actions: start a drag of the bar (grip), show the chat panel docked to the bar
//! (`panel_window`; after every turn, or toggled by the speech-bubbles command), hide it again (Escape), open the sign-in page
//! or (gear command) the settings page in the text window above the bar, or fold bar, chat panel and text window back into the
//! circle. Folding reloads the bar page and the chat panel while they are hidden, so the next open starts a fresh order with an
//! empty conversation. The actions run on the async runtime,
//! never inside the navigation callback (creating the answer window on the main thread there blocks the event loop), except
//! the drag, which must start on the main thread at once while the mouse button is still held.
//! Like the answer window it grants the microphone (dictation) and nothing else, defines the shell marker before any page
//! script and understands the shell signals (`shell_signal`): reset the microphone permission, open the Windows microphone
//! settings.
//! The native drag-and-drop handler is off, so files dropped onto the bar reach the page as HTML drop events (attachments);
//! a drop the page does not take would navigate to `file://`, which the navigation check denies.

use crate::bar_signal::{classify, BarNavigation, BarSignal, BAR_PATH, BAR_SHELL_PARAMETER, BAR_SHELL_VALUE};
use crate::mic_permission;
use crate::native_drag;
use crate::panel_window;
use crate::permission;
use crate::shell_signal::{self, SHELL_MARKER_SCRIPT};
use crate::circle::{self, CircleState, CIRCLE_LABEL};
use crate::placement::{centred_on, physical, restore_saved, ScaledArea};
use crate::reachability::{server_reachable, PROBE_TIMEOUT};
use crate::server_url::settings_url;
use crate::settings::{SavedPosition, SettingsStore};
use crate::text_window::{self, login_url, scaled_work_area, window_rect, work_area};
use std::sync::atomic::{AtomicBool, AtomicIsize, AtomicU64, Ordering};
use std::sync::{Arc, Mutex};
use std::thread;
use std::time::Duration;
use tauri::webview::{NewWindowResponse, PageLoadEvent};
use tauri::{AppHandle, LogicalSize, Manager, PhysicalPosition, WebviewUrl, WebviewWindow, WebviewWindowBuilder, WindowEvent};
use url::Url;

pub const BAR_LABEL: &str = "bar";
const BAR_TITLE: &str = "Pennino";
const BAR_WIDTH: f64 = 640.0;
const BAR_HEIGHT: f64 = 72.0;
const READY_TIMEOUT: Duration = Duration::from_secs(8);

/// What the shell knows about the bar page: whether it reported ready since its last load, whether an open waits for that,
/// a counter that retires old ready timers, and where the shell itself last placed the bar (moves to any other place are
/// the owner's drags and are remembered).
#[derive(Default)]
pub struct BarState {
    ready: AtomicBool,
    pending_open: AtomicBool,
    watch_generation: AtomicU64,
    placed: Mutex<Option<PhysicalPosition<i32>>>,
    native_handle: AtomicIsize,
}

impl BarState {
    fn placed(&self) -> Option<PhysicalPosition<i32>> {
        *self.placed.lock().unwrap_or_else(|poisoned| poisoned.into_inner())
    }

    fn set_placed(&self, position: PhysicalPosition<i32>) {
        *self.placed.lock().unwrap_or_else(|poisoned| poisoned.into_inner()) = Some(position);
    }
}

/// Creates the hidden bar at start, so its page is usually ready before the first click.
pub fn prepare(app: &AppHandle) {
    if app.get_webview_window(BAR_LABEL).is_none() {
        if let Err(error) = create(app) {
            eprintln!("could not prepare the bar: {error}");
        }
    }
}

/// Opens the bar (one click on the circle): checks the server, then shows the bar as soon as its page is ready. A second
/// click while an open is under way does nothing.
pub fn open(app: &AppHandle) -> tauri::Result<()> {
    let state = app.state::<BarState>();
    if state.pending_open.swap(true, Ordering::SeqCst) {
        return Ok(());
    }
    circle::set_state(app, CircleState::Opening);
    let app = app.clone();
    tauri::async_runtime::spawn(async move {
        if !reachable(&app).await {
            app.state::<BarState>().pending_open.store(false, Ordering::SeqCst);
            circle::set_state(&app, CircleState::Unreachable);
            return;
        }
        if let Err(error) = open_when_ready(&app) {
            eprintln!("could not open the bar: {error}");
            app.state::<BarState>().pending_open.store(false, Ordering::SeqCst);
            circle::set_state(&app, CircleState::Unreachable);
        }
    });
    Ok(())
}

/// Hides bar and answer window, shows the circle again and reloads the hidden bar page for the next order.
pub fn fold(app: &AppHandle) -> tauri::Result<()> {
    text_window::hide(app)?;
    panel_window::reset(app)?;
    if let Some(bar) = app.get_webview_window(BAR_LABEL) {
        bar.hide()?;
        reload(app, &bar)?;
    }
    if let Some(circle) = app.get_webview_window(CIRCLE_LABEL) {
        circle.show()?;
    }
    circle::set_state(app, CircleState::Idle);
    Ok(())
}

fn open_when_ready(app: &AppHandle) -> tauri::Result<()> {
    let bar = match app.get_webview_window(BAR_LABEL) {
        Some(bar) => {
            if !app.state::<BarState>().ready.load(Ordering::SeqCst) {
                reload(app, &bar)?;
                panel_window::reset(app)?;
            }
            bar
        }
        None => create(app)?,
    };
    if app.state::<BarState>().ready.load(Ordering::SeqCst) {
        return show(app, &bar);
    }
    watch_ready(app);
    Ok(())
}

fn on_ready(app: &AppHandle) -> tauri::Result<()> {
    let state = app.state::<BarState>();
    state.ready.store(true, Ordering::SeqCst);
    if !state.pending_open.load(Ordering::SeqCst) {
        return Ok(());
    }
    match app.get_webview_window(BAR_LABEL) {
        Some(bar) => show(app, &bar),
        None => Ok(()),
    }
}

/// Places and shows the bar with the focus, hides the circle; an open answer window moves above the bar.
fn show(app: &AppHandle, bar: &WebviewWindow) -> tauri::Result<()> {
    let state = app.state::<BarState>();
    state.pending_open.store(false, Ordering::SeqCst);
    if let Some((x, y)) = place(app, bar)? {
        let position = PhysicalPosition::new(x, y);
        state.set_placed(position);
        bar.set_position(position)?;
        bar.set_size(LogicalSize::new(BAR_WIDTH, BAR_HEIGHT))?;
    }
    if let Some(circle) = app.get_webview_window(CIRCLE_LABEL) {
        circle.hide()?;
    }
    circle::set_state(app, CircleState::Idle);
    bar.show()?;
    bar.set_focus()?;
    if text_window::is_visible(app) {
        text_window::show_target_above(app, bar, None, false)?;
        bar.set_focus()?;
    }
    panel_window::follow_bar(app, bar)?;
    Ok(())
}

/// The saved bar place when it is still on a monitor, else centred on the circle; kept inside the work area.
fn place(app: &AppHandle, bar: &WebviewWindow) -> tauri::Result<Option<(i32, i32)>> {
    let areas: Vec<ScaledArea> = bar.available_monitors()?.iter().map(scaled_work_area).collect();
    let saved = app.state::<Arc<SettingsStore>>().bar_position();
    if let Some(position) =
        saved.and_then(|saved| restore_saved(saved.x, saved.y, saved.scale, BAR_WIDTH, BAR_HEIGHT, &areas))
    {
        return Ok(Some(position));
    }
    let Some(circle) = app.get_webview_window(CIRCLE_LABEL) else { return Ok(None) };
    let Some(monitor) = circle.current_monitor()? else { return Ok(None) };
    let scale = monitor.scale_factor();
    Ok(Some(centred_on(window_rect(&circle)?, physical(BAR_WIDTH, scale), physical(BAR_HEIGHT, scale), work_area(&monitor))))
}

/// Folds back and marks the circle when the bar page does not report ready in time.
fn watch_ready(app: &AppHandle) {
    let state = app.state::<BarState>();
    let generation = state.watch_generation.fetch_add(1, Ordering::SeqCst) + 1;
    let app = app.clone();
    thread::spawn(move || {
        thread::sleep(READY_TIMEOUT);
        let state = app.state::<BarState>();
        if state.watch_generation.load(Ordering::SeqCst) != generation || state.ready.load(Ordering::SeqCst) {
            return;
        }
        println!("the bar page did not report ready in time");
        state.pending_open.store(false, Ordering::SeqCst);
        let handle = app.clone();
        tauri::async_runtime::spawn(async move { fold_unreachable(&handle) });
    });
}

fn fold_unreachable(app: &AppHandle) {
    if let Err(error) = fold(app) {
        eprintln!("could not fold the bar: {error}");
    }
    circle::set_state(app, CircleState::Unreachable);
}

/// Escape in the bar: hides a visible chat panel (the focus stays in the bar), else folds everything.
fn escape(app: &AppHandle) -> tauri::Result<()> {
    if !panel_window::is_visible(app) {
        return fold(app);
    }
    panel_window::hide(app)?;
    match app.get_webview_window(BAR_LABEL) {
        Some(bar) => bar.set_focus(),
        None => Ok(()),
    }
}

async fn reachable(app: &AppHandle) -> bool {
    let server = server(app);
    tauri::async_runtime::spawn_blocking(move || server_reachable(&server, PROBE_TIMEOUT)).await.unwrap_or(false)
}

fn reload(app: &AppHandle, bar: &WebviewWindow) -> tauri::Result<()> {
    app.state::<BarState>().ready.store(false, Ordering::SeqCst);
    bar.navigate(bar_url(&server(app)))
}

async fn act(app: &AppHandle, signal: BarSignal) -> tauri::Result<()> {
    match signal {
        BarSignal::Close => return fold(app),
        BarSignal::Escape => return escape(app),
        BarSignal::Ready => return on_ready(app),
        _ => {}
    }
    let Some(bar) = app.get_webview_window(BAR_LABEL) else { return Ok(()) };
    if !bar.is_visible()? {
        println!("bar signal ignored, the bar is folded");
        return Ok(());
    }
    if !reachable(app).await {
        fold_unreachable(app);
        return Ok(());
    }
    match signal {
        BarSignal::Sent(order_id) => panel_window::show_docked(app, &bar, Some(&order_id)),
        BarSignal::Login => text_window::show_target_above(app, &bar, Some(login_url(&server(app))), true),
        BarSignal::ToggleAnswer => panel_window::toggle(app, &bar),
        BarSignal::Settings => text_window::show_target_above(app, &bar, Some(settings_url(&server(app))), true),
        BarSignal::Close | BarSignal::Escape | BarSignal::Ready | BarSignal::Drag => Ok(()),
    }
}

fn server(app: &AppHandle) -> Url {
    app.state::<Arc<SettingsStore>>().server_url()
}

fn bar_url(server: &Url) -> Url {
    let mut url = server.join(BAR_PATH).unwrap_or_else(|_| server.clone());
    url.query_pairs_mut().clear().append_pair(BAR_SHELL_PARAMETER, BAR_SHELL_VALUE);
    url
}

/// A move of the visible bar to a place the shell did not set is the owner's drag: remember it and take the answer window
/// along. Runs on the async runtime, not in the window event callback.
fn on_moved(app: &AppHandle, position: PhysicalPosition<i32>) {
    let handle = app.clone();
    tauri::async_runtime::spawn(async move {
        let state = handle.state::<BarState>();
        if state.placed() == Some(position) {
            return;
        }
        let Some(bar) = handle.get_webview_window(BAR_LABEL) else { return };
        if !bar.is_visible().unwrap_or(false) {
            return;
        }
        state.set_placed(position);
        let scale = bar.scale_factor().ok();
        handle.state::<Arc<SettingsStore>>().remember_bar_position(SavedPosition { x: position.x, y: position.y, scale });
        if let Err(error) = text_window::follow_bar(&handle, &bar) {
            eprintln!("the answer window could not follow the bar: {error}");
        }
        if let Err(error) = panel_window::follow_bar(&handle, &bar) {
            eprintln!("the chat panel could not follow the bar: {error}");
        }
    });
}

/// After a move across monitors Windows reports the new scale; the remembered bar place takes it when the bar is there.
fn on_scale_changed(app: &AppHandle, scale: f64) {
    let handle = app.clone();
    tauri::async_runtime::spawn(async move {
        let Some(bar) = handle.get_webview_window(BAR_LABEL) else { return };
        if let Ok(position) = bar.outer_position() {
            handle.state::<Arc<SettingsStore>>().correct_bar_scale(position.x, position.y, scale);
        }
        if let Err(error) = panel_window::follow_bar(&handle, &bar) {
            eprintln!("the chat panel could not follow the bar: {error}");
        }
    });
}

/// A page load that starts on its own while the bar is visible (a reload) must also report ready, or the bar folds.
fn on_load_started(app: &AppHandle) {
    app.state::<BarState>().ready.store(false, Ordering::SeqCst);
    let handle = app.clone();
    tauri::async_runtime::spawn(async move {
        let visible = handle.get_webview_window(BAR_LABEL).and_then(|bar| bar.is_visible().ok()).unwrap_or(false);
        if visible {
            watch_ready(&handle);
        }
    });
}

fn create(app: &AppHandle) -> tauri::Result<WebviewWindow> {
    let server = server(app);
    let navigation_server = server.clone();
    let handle = app.clone();
    let dragging = app.clone();
    let loading = app.clone();
    let signalling = app.clone();
    let signal_server = server.clone();
    app.state::<BarState>().ready.store(false, Ordering::SeqCst);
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
        .disable_drag_drop_handler()
        .initialization_script(SHELL_MARKER_SCRIPT)
        .on_permission_request(|_webview, kind| permission::decide(kind))
        .on_navigation(move |target| {
            if let Some(signal) = shell_signal::classify(&signal_server, target) {
                mic_permission::act(&signalling, BAR_LABEL, signal);
                return false;
            }
            match classify(&navigation_server, target) {
            BarNavigation::Allow => true,
            BarNavigation::Signal(BarSignal::Drag) => {
                let handle = dragging.state::<BarState>().native_handle.load(Ordering::SeqCst);
                if handle != 0 {
                    native_drag::start(handle);
                }
                false
            }
            BarNavigation::Signal(signal) => {
                let app = handle.clone();
                tauri::async_runtime::spawn(async move {
                    if let Err(error) = act(&app, signal).await {
                        eprintln!("bar action failed: {error}");
                    }
                });
                false
            }
            BarNavigation::Deny => {
                println!("bar navigation blocked");
                false
            }
        }})
        .on_page_load(move |_window, payload| {
            if payload.event() == PageLoadEvent::Started {
                on_load_started(&loading);
            }
        })
        .on_new_window(|_target, _features| NewWindowResponse::Deny)
        .build()?;
    if let Some(handle) = native_drag::handle_of(&window) {
        app.state::<BarState>().native_handle.store(handle, Ordering::SeqCst);
    }
    let events = app.clone();
    window.on_window_event(move |event| match event {
        WindowEvent::CloseRequested { api, .. } => {
            api.prevent_close();
            if let Err(error) = fold(&events) {
                eprintln!("could not fold the bar: {error}");
            }
        }
        WindowEvent::Moved(position) => on_moved(&events, *position),
        WindowEvent::ScaleFactorChanged { scale_factor, .. } => on_scale_changed(&events, *scale_factor),
        _ => {}
    });
    Ok(window)
}

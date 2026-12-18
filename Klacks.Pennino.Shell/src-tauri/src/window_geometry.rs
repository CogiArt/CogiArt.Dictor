// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! Reads window and monitor geometry from Tauri in physical pixels for the pure placement math (`placement`): a window's
//! outer rectangle and a monitor's work area (screen without the taskbar), alone or with its scale factor.

use crate::placement::{Rect, ScaledArea};
use tauri::{Monitor, WebviewWindow};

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

/// The work area of a monitor (screen without the taskbar) in physical pixels.
pub fn work_area(monitor: &Monitor) -> Rect {
    let work = monitor.work_area();
    Rect { x: work.position.x, y: work.position.y, width: work.size.width as i32, height: work.size.height as i32 }
}

// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! Moves a shell window with the mouse the way Windows moves a window by its title bar: release the mouse capture and post
//! `WM_NCLBUTTONDOWN` with `HTCAPTION`, so the system runs its own move loop until the button goes up (across monitors,
//! with the per-monitor scale handled by Windows). Used by the circle (after the move threshold) and by the bar's grip.
//!
//! Why not Tauri's `start_dragging`: tao sets an internal "dragging" flag that only `WM_EXITSIZEMOVE` clears. When the button
//! is already up by the time the call arrives (a short click on the grip, or a synthetic test call), Windows starts no move
//! loop, the flag stays set and every later drag of that window is ignored until the shell restarts. Seen on 2026-12-17:
//! after such calls neither the circle nor the bar could be dragged any more. This module keeps no state, and it starts a
//! drag only while the primary button is really held.

use tauri::WebviewWindow;

const LOW_WORD_MASK: u32 = 0xFFFF;
const HIGH_WORD_SHIFT: u32 = 16;

#[cfg(windows)]
mod win32 {
    use std::ffi::c_void;

    pub const WM_NCLBUTTONDOWN: u32 = 0x00A1;
    pub const HTCAPTION: usize = 2;
    pub const VK_LBUTTON: i32 = 0x01;
    pub const VK_RBUTTON: i32 = 0x02;
    pub const SM_SWAPBUTTON: i32 = 23;
    pub const KEY_DOWN_MASK: u16 = 0x8000;

    #[repr(C)]
    #[derive(Default)]
    pub struct Point {
        pub x: i32,
        pub y: i32,
    }

    #[link(name = "user32")]
    extern "system" {
        pub fn ReleaseCapture() -> i32;
        pub fn PostMessageW(window: *mut c_void, message: u32, wparam: usize, lparam: isize) -> i32;
        pub fn GetAsyncKeyState(key: i32) -> i16;
        pub fn GetSystemMetrics(index: i32) -> i32;
        pub fn GetCursorPos(point: *mut Point) -> i32;
    }
}

/// The cursor position packed like `MAKELPARAM(x, y)` (each a signed 16-bit screen coordinate).
pub fn pack_point(x: i32, y: i32) -> isize {
    let packed = ((x as u32) & LOW_WORD_MASK) | (((y as u32) & LOW_WORD_MASK) << HIGH_WORD_SHIFT);
    packed as i32 as isize
}

/// The native window handle, read once when the window is made (reading it inside a navigation callback is avoided).
#[cfg(windows)]
pub fn handle_of(window: &WebviewWindow) -> Option<isize> {
    window.hwnd().ok().map(|handle| handle.0 as isize)
}

#[cfg(not(windows))]
pub fn handle_of(_window: &WebviewWindow) -> Option<isize> {
    None
}

/// Starts the system move loop for the window when the primary mouse button is held; returns whether it started. Must run
/// on the main thread (the thread that owns the window), where Tauri runs sync commands and navigation callbacks.
#[cfg(windows)]
pub fn start(handle: isize) -> bool {
    use win32::*;
    let primary = if unsafe { GetSystemMetrics(SM_SWAPBUTTON) } != 0 { VK_RBUTTON } else { VK_LBUTTON };
    let held = (unsafe { GetAsyncKeyState(primary) } as u16) & KEY_DOWN_MASK != 0;
    if !held {
        return false;
    }
    let mut cursor = Point::default();
    if unsafe { GetCursorPos(&mut cursor) } == 0 {
        return false;
    }
    unsafe {
        ReleaseCapture();
        PostMessageW(handle as *mut std::ffi::c_void, WM_NCLBUTTONDOWN, HTCAPTION, pack_point(cursor.x, cursor.y)) != 0
    }
}

/// Other systems: the shell targets Windows; there the window simply does not move.
#[cfg(not(windows))]
pub fn start(_handle: isize) -> bool {
    false
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn point_is_packed_as_two_signed_words() {
        assert_eq!(pack_point(10, 20), 0x0014_000A);
        assert_eq!(pack_point(-2560, 100) & 0xFFFF, 0xF600);
        assert_eq!((pack_point(-2560, 100) >> 16) & 0xFFFF, 100);
        assert_eq!(pack_point(5, -1), 0xFFFF_0005_u32 as i32 as isize);
    }
}
